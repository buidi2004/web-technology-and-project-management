using System.Text.Json;
using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Internship.Domain.Services;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.Services;

public sealed record CriterionTemplate(string Name, decimal Weight);
public sealed record CriterionInput(string Name, decimal Score);
public sealed record EvaluationRequest(Guid InternshipId, EvaluatorRole Role, IReadOnlyList<CriterionInput> Criteria,
    string? Comment, bool Submit, Guid? SignedFileAttachmentId);
public sealed record EvaluationDto(Guid Id, Guid InternshipId, EvaluatorRole EvaluatorRole, IReadOnlyList<RubricCriterionScore> Criteria,
    decimal Score, string? Comment, bool IsDraft, bool IsLocked, DateTime? SubmittedAt, string? SignedFileUrl);
public sealed record UnlockRequest(string Reason);
public sealed record FinalizeResult(Guid InternshipId, decimal FinalScore, bool Passed, string? FailReason);

/// <summary>Chấm điểm theo rubric, tính điểm tổng kết, công bố, mở khóa (BR-14, BR-15).</summary>
public sealed class EvaluationService(IAppDbContext db, ICurrentUserService me, Notifier notifier, InternshipService internships, FileService files, TimeProvider clock)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static IReadOnlyList<CriterionTemplate> TemplateFor(EvaluatorRole role) => role switch
    {
        EvaluatorRole.Company =>
        [
            new("Chuyên cần, kỷ luật", 20), new("Thái độ, tinh thần học hỏi", 20), new("Kiến thức, kỹ năng chuyên môn", 30),
            new("Kết quả công việc", 20), new("Giao tiếp, làm việc nhóm", 10)
        ],
        EvaluatorRole.LecturerProcess => [new("Quá trình thực tập", 100)],
        EvaluatorRole.LecturerReport or EvaluatorRole.Reviewer =>
        [
            new("Hiểu biết về đơn vị và công việc", 20), new("Nội dung chuyên môn, giải quyết vấn đề", 40),
            new("Hình thức trình bày, đúng mẫu", 20), new("Bài học rút ra, đề xuất", 20)
        ],
        _ => throw new BadRequestException("Vai trò đánh giá không hợp lệ")
    };

    private static EvaluationDto ToDto(Evaluation e) => new(e.Id, e.InternshipId, e.EvaluatorRole,
        JsonSerializer.Deserialize<List<RubricCriterionScore>>(e.CriteriaJson, Json) ?? [], e.Score, e.Comment, e.IsDraft, e.IsLocked,
        e.SubmittedAt, e.SignedFileUrl);

    public async Task<EvaluationDto> SaveAsync(EvaluationRequest r, CancellationToken ct)
    {
        if (!Enum.IsDefined(r.Role)) throw new BadRequestException("Vai trò đánh giá không hợp lệ");
        var i = await internships.LoadForUserAsync(r.InternshipId, ct);
        var cfg = i.Period.GetConfig();
        var now = clock.GetUtcNow().UtcDateTime;
        var uid = me.GetRequiredUserId();

        if (i.Period.Status == PeriodStatus.Closed)
            throw new ConflictException("Đợt thực tập đã đóng, không thể chấm hoặc sửa điểm");
        if (i.Status is InternshipStatus.Draft or InternshipStatus.Pending or InternshipStatus.NeedsRevision
            or InternshipStatus.Rejected or InternshipStatus.Cancelled)
            throw new ConflictException("Không thể chấm điểm cho hồ sơ ở trạng thái này");

        var isAdminOverride = false;
        switch (r.Role)
        {
            case EvaluatorRole.Company:
                if (me.Role == Role.Admin)
                {
                    // BR-28: Giáo vụ xử lý nhập điểm thay theo quy chế khi doanh nghiệp không nộp phiếu (có AuditLog).
                    isAdminOverride = true;
                }
                else
                {
                    if (me.Role != Role.CompanyMember) throw new ForbiddenException("Chỉ doanh nghiệp tiếp nhận hoặc Giáo vụ mới chấm phiếu này");
                    if (now < i.EndDate.AddDays(-cfg.EvaluationOpenBeforeEndDays)) throw new ConflictException($"Phiếu đánh giá mở trước ngày kết thúc {cfg.EvaluationOpenBeforeEndDays} ngày");
                }
                break;
            case EvaluatorRole.LecturerProcess or EvaluatorRole.LecturerReport:
                if (me.Role != Role.Lecturer || i.LecturerId != uid) throw new ForbiddenException("Chỉ GVHD mới chấm");
                if (r.Role == EvaluatorRole.LecturerProcess && cfg.ProcessWeight <= 0) throw new BadRequestException("Đợt này không có điểm quá trình");
                if (r.Role == EvaluatorRole.LecturerReport && cfg.ReportWeight <= 0) throw new BadRequestException("Đợt này không có điểm báo cáo");
                if (r.Role == EvaluatorRole.LecturerReport && i.Status != InternshipStatus.Grading) throw new ConflictException("Chỉ chấm báo cáo sau hạn nộp (đang ở giai đoạn chấm)");
                break;
            case EvaluatorRole.Reviewer:
                if (me.Role != Role.Lecturer || i.ReviewerId != uid) throw new ForbiddenException("Chỉ GVPB mới chấm");
                if (cfg.ReviewerWeight <= 0) throw new BadRequestException("Đợt này không có điểm phản biện");
                if (i.Status != InternshipStatus.Grading) throw new ConflictException("Chỉ chấm trong giai đoạn chấm điểm");
                break;
            default:
                throw new BadRequestException("Vai trò đánh giá không hợp lệ");
        }
        if (i.IsScoreLocked) throw new ConflictException("Điểm đã được chốt, cần Giáo vụ mở khóa");

        var existing = await db.Evaluations.FirstOrDefaultAsync(e => e.InternshipId == i.Id && e.EvaluatorRole == r.Role, ct);
        if (existing is { IsLocked: true }) throw new ConflictException("Phiếu đã nộp và bị khóa, cần Giáo vụ mở khóa (BR-15)");

        var template = TemplateFor(r.Role);
        var inputCriteria = r.Criteria ?? [];
        var noReport = r.Role is EvaluatorRole.LecturerReport or EvaluatorRole.Reviewer &&
            !await db.Reports.AnyAsync(x => x.InternshipId == i.Id && x.Type == ReportType.FinalReport, ct);
        List<RubricCriterionScore> scores;
        if (noReport)
        {
            // Ngoại lệ: SV không nộp báo cáo -> điểm báo cáo bằng 0 kèm ghi chú.
            scores = template.Select(t => new RubricCriterionScore(t.Name, t.Weight, 0m)).ToList();
            r = r with { Comment = (string.IsNullOrWhiteSpace(r.Comment) ? "" : r.Comment + " ") + "(SV không nộp báo cáo)" };
        }
        else
        {
            scores = [];
            foreach (var t in template)
            {
                var input = inputCriteria.FirstOrDefault(c => c.Name == t.Name);
                if (input is null) { if (r.Submit) throw new BadRequestException($"Thiếu tiêu chí: {t.Name}"); continue; }
                scores.Add(new RubricCriterionScore(t.Name, t.Weight, input.Score));
            }
            if (!r.Submit && scores.Count < template.Count)
                scores.AddRange(template.Where(t => scores.All(s => s.Name != t.Name)).Select(t => new RubricCriterionScore(t.Name, t.Weight, 0m)));
        }
        decimal total;
        try { total = ScoringCalculator.CalculateRubricScore(scores); }
        catch (ArgumentException ex) { throw new BadRequestException(ex.Message); }

        var e = existing ?? db.Evaluations.Add(new Evaluation { InternshipId = i.Id, EvaluatorId = uid, EvaluatorRole = r.Role }).Entity;
        e.EvaluatorId = uid;
        e.CriteriaJson = JsonSerializer.Serialize(scores, Json); e.Score = total; e.Comment = r.Comment;
        if (r.SignedFileAttachmentId is { } aid)
        {
            var attachment = await files.GetAsync(aid, "evaluation", ct);
            if (attachment.UploadedByUserId != uid) throw new ForbiddenException("Tệp đánh giá không thuộc về bạn");
            var fileUrl = $"/api/files/{aid}";
            var otherEvaluations = db.Evaluations.Where(x => x.SignedFileUrl == fileUrl);
            if (existing is not null) otherEvaluations = otherEvaluations.Where(x => x.Id != existing.Id);
            if (await otherEvaluations.AnyAsync(ct))
                throw new ConflictException("Tệp đánh giá đã được gắn với một phiếu khác");
            e.SignedFileUrl = fileUrl;
        }
        e.IsDraft = !r.Submit; e.IsLocked = r.Submit; e.SubmittedAt = r.Submit ? now : null;

        if (r.Submit)
        {
            switch (r.Role)
            {
                case EvaluatorRole.Company: i.CompanyScore = total; break;
                case EvaluatorRole.LecturerProcess: i.ProcessScore = total; break;
                case EvaluatorRole.LecturerReport: i.ReportScore = total; break;
                case EvaluatorRole.Reviewer: i.ReviewerScore = total; break;
            }
            if (!isAdminOverride)
                await notifier.NotifyRoleAsync(Role.Admin, "Có phiếu điểm mới", $"{i.Student.User.FullName} - {r.Role}", "EvaluationSubmitted", i.Id.ToString(), ct);
        }
        var auditAction = isAdminOverride
            ? (r.Submit ? "AdminOverrideEvaluation" : "AdminSaveEvaluationDraft")
            : (r.Submit ? "SubmitEvaluation" : "SaveEvaluationDraft");
        notifier.Audit(auditAction, "Evaluation", e.Id, newValues: new { r.Role, total, isAdminOverride }, reason: isAdminOverride ? r.Comment : null);
        await db.SaveChangesAsync(ct);
        return ToDto(e);
    }

    public async Task<IReadOnlyList<EvaluationDto>> ListAsync(Guid internshipId, CancellationToken ct)
    {
        var i = await internships.AuthorizeReadAsync(internshipId, ct);
        var q = db.Evaluations.AsNoTracking().Where(e => e.InternshipId == i.Id);
        var uid = me.GetRequiredUserId();
        if (me.Role == Role.Student)
        {
            if (!i.IsScorePublished) return [];
            q = q.Where(e => !e.IsDraft);
        }
        else if (me.Role == Role.CompanyMember) q = q.Where(e => e.EvaluatorRole == EvaluatorRole.Company);
        else if (me.Role == Role.Lecturer) q = q.Where(e => e.EvaluatorId == uid || i.LecturerId == uid);
        return (await q.ToListAsync(ct)).Select(ToDto).ToList();
    }

    /// <summary>AD-07: tính điểm tổng kết (BR-14) và chốt (khóa).</summary>
    public async Task<FinalizeResult> FinalizeAsync(Guid internshipId, CancellationToken ct)
    {
        var i = Guard.Found(await db.Internships.Include(x => x.Period).FirstOrDefaultAsync(x => x.Id == internshipId, ct), "Đăng ký thực tập");
        if (i.Period.Status == PeriodStatus.Closed)
            throw new ConflictException("Đợt thực tập đã đóng, không thể chốt điểm");
        if (i.Status is not (InternshipStatus.Grading or InternshipStatus.Passed or InternshipStatus.Failed))
            throw new ConflictException("Chỉ chốt điểm khi đang ở giai đoạn chấm");
        if (i.IsScoreLocked) throw new ConflictException("Điểm đã chốt");
        // Sau UnlockAsync các phiếu cũ trở về nháp nhưng cột điểm trên Internships vẫn giữ giá trị cũ:
        // chặn chốt cho tới khi mọi phiếu nháp được nộp lại, tránh chốt nhầm điểm cũ (BR-15, BR-16).
        var draftCount = await db.Evaluations.CountAsync(e => e.InternshipId == i.Id && e.IsDraft, ct);
        if (draftCount > 0)
            throw new ConflictException($"Còn {draftCount} phiếu đánh giá đang ở trạng thái nháp (chưa nộp hoặc vừa mở khóa). Cần nộp lại trước khi chốt điểm.");
        FinalScoreResult res;
        try { res = ScoringCalculator.CalculateFinalScore(i.Period.Type, i.Period.GetConfig(), i.CompanyScore, i.ProcessScore, i.ReportScore, i.ReviewerScore); }
        catch (InvalidOperationException ex) { throw new ConflictException(ex.Message); }
        var old = new { i.FinalScore, i.Status };
        i.FinalScore = res.FinalScore; i.Status = res.Passed ? InternshipStatus.Passed : InternshipStatus.Failed; i.IsScoreLocked = true;
        notifier.Audit("FinalizeScore", "Internship", i.Id, old, new { i.FinalScore, i.Status });
        await db.SaveChangesAsync(ct);
        return new FinalizeResult(i.Id, res.FinalScore, res.Passed, res.FailReason);
    }

    public async Task<int> PublishPeriodAsync(Guid periodId, CancellationToken ct)
    {
        var period = Guard.Found(await db.Periods.AsNoTracking().FirstOrDefaultAsync(p => p.Id == periodId, ct), "Đợt thực tập");
        if (period.Status == PeriodStatus.Closed)
            throw new ConflictException("Đợt thực tập đã đóng, không thể công bố điểm");
        var list = await db.Internships.Where(i => i.PeriodId == periodId && i.IsScoreLocked && !i.IsScorePublished).ToListAsync(ct);
        var now = clock.GetUtcNow().UtcDateTime;
        foreach (var i in list)
        {
            i.IsScorePublished = true; i.ScorePublishedAt = now;
            notifier.Notify(i.StudentId, "Công bố điểm thực tập", FormattableString.Invariant($"Điểm tổng kết: {i.FinalScore:0.0}"), "EvaluationPublished", i.Id.ToString());
        }
        notifier.Audit("PublishScores", "InternshipPeriod", periodId, newValues: new { count = list.Count });
        await db.SaveChangesAsync(ct);
        return list.Count;
    }

    public async Task PublishOneAsync(Guid internshipId, CancellationToken ct)
    {
        var i = Guard.Found(await db.Internships.Include(x => x.Period).FirstOrDefaultAsync(x => x.Id == internshipId, ct), "Đăng ký thực tập");
        if (i.Period.Status == PeriodStatus.Closed)
            throw new ConflictException("Đợt thực tập đã đóng, không thể công bố điểm");
        if (!i.IsScoreLocked) throw new ConflictException("Cần chốt điểm trước khi công bố");
        if (i.IsScorePublished) return;
        i.IsScorePublished = true; i.ScorePublishedAt = clock.GetUtcNow().UtcDateTime;
        notifier.Notify(i.StudentId, "Công bố điểm thực tập", FormattableString.Invariant($"Điểm tổng kết: {i.FinalScore:0.0}"), "EvaluationPublished", i.Id.ToString());
        notifier.Audit("PublishScore", "Internship", i.Id);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>BR-15: mở khóa kèm lý do; lưu giá trị cũ. BR-19: điểm đã ghi chuỗi (có chứng nhận hiệu lực) thì phải thu hồi trước.</summary>
    public async Task UnlockAsync(Guid internshipId, UnlockRequest r, CancellationToken ct)
    {
        Guard.Require(!string.IsNullOrWhiteSpace(r.Reason), "Phải nhập lý do mở khóa");
        var reason = r.Reason.Trim();
        var i = Guard.Found(await db.Internships.Include(x => x.Period).Include(x => x.Evaluations).FirstOrDefaultAsync(x => x.Id == internshipId, ct), "Đăng ký thực tập");
        if (i.Period.Status == PeriodStatus.Closed)
            throw new ConflictException("Đợt thực tập đã đóng, không thể mở khóa sửa điểm");
        var certs = await db.BlockchainRecords.Where(b => b.InternshipId == i.Id && b.RecordType == BlockchainRecordType.Certificate &&
            b.Status != BlockchainRecordStatus.Revoked).CountAsync(ct);
        if (certs > 0)
            throw new ConflictException("Hồ sơ đã có chứng nhận số hiệu lực. Phải thu hồi chứng nhận trước khi mở khóa sửa điểm (BR-19); " +
                "sau khi công bố lại, chứng nhận mới sẽ tự liên kết với bản đã thu hồi.");
        var old = new { i.CompanyScore, i.ProcessScore, i.ReportScore, i.ReviewerScore, i.FinalScore, i.Status, i.IsScorePublished };
        i.IsScoreLocked = false; i.IsScorePublished = false; i.ScorePublishedAt = null; i.Status = InternshipStatus.Grading;
        foreach (var e in i.Evaluations.Where(e => e.IsLocked))
        {
            e.IsLocked = false; e.IsDraft = true; e.UnlockReason = reason; e.UnlockedByUserId = me.UserId; e.UnlockedAt = clock.GetUtcNow().UtcDateTime;
        }
        notifier.Audit("UnlockScore", "Internship", i.Id, old, new { unlocked = true }, reason);
        await db.SaveChangesAsync(ct);
    }
}
