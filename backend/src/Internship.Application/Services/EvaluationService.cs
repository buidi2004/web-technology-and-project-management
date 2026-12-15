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
        _ =>
        [
            new("Hiểu biết về đơn vị và công việc", 20), new("Nội dung chuyên môn, giải quyết vấn đề", 40),
            new("Hình thức trình bày, đúng mẫu", 20), new("Bài học rút ra, đề xuất", 20)
        ]
    };

    private static EvaluationDto ToDto(Evaluation e) => new(e.Id, e.InternshipId, e.EvaluatorRole,
        JsonSerializer.Deserialize<List<RubricCriterionScore>>(e.CriteriaJson, Json) ?? [], e.Score, e.Comment, e.IsDraft, e.IsLocked,
        e.SubmittedAt, e.SignedFileUrl);

    public async Task<EvaluationDto> SaveAsync(EvaluationRequest r, CancellationToken ct)
    {
        var i = await internships.LoadForUserAsync(r.InternshipId, ct);
        var cfg = i.Period.GetConfig();
        var now = clock.GetUtcNow().UtcDateTime;
        var uid = me.GetRequiredUserId();

        switch (r.Role)
        {
            case EvaluatorRole.Company:
                if (me.Role != Role.CompanyMember) throw new ForbiddenException("Chỉ doanh nghiệp tiếp nhận mới chấm phiếu này");
                if (now < i.EndDate.AddDays(-cfg.EvaluationOpenBeforeEndDays)) throw new ConflictException($"Phiếu đánh giá mở trước ngày kết thúc {cfg.EvaluationOpenBeforeEndDays} ngày");
                break;
            case EvaluatorRole.LecturerProcess or EvaluatorRole.LecturerReport:
                if (me.Role != Role.Lecturer || i.LecturerId != uid) throw new ForbiddenException("Chỉ GVHD mới chấm");
                if (r.Role == EvaluatorRole.LecturerProcess && cfg.ProcessWeight <= 0) throw new BadRequestException("Đợt này không có điểm quá trình");
                if (r.Role == EvaluatorRole.LecturerReport && i.Status != InternshipStatus.Grading) throw new ConflictException("Chỉ chấm báo cáo sau hạn nộp (đang ở giai đoạn chấm)");
                break;
            case EvaluatorRole.Reviewer:
                if (me.Role != Role.Lecturer || i.ReviewerId != uid) throw new ForbiddenException("Chỉ GVPB mới chấm");
                if (cfg.ReviewerWeight <= 0) throw new BadRequestException("Đợt này không có điểm phản biện");
                if (i.Status != InternshipStatus.Grading) throw new ConflictException("Chỉ chấm trong giai đoạn chấm điểm");
                break;
        }
        if (i.IsScoreLocked) throw new ConflictException("Điểm đã được chốt, cần Giáo vụ mở khóa");

        var existing = await db.Evaluations.FirstOrDefaultAsync(e => e.InternshipId == i.Id && e.EvaluatorRole == r.Role, ct);
        if (existing is { IsLocked: true }) throw new ConflictException("Phiếu đã nộp và bị khóa, cần Giáo vụ mở khóa (BR-15)");

        var template = TemplateFor(r.Role);
        var noReport = r.Role is EvaluatorRole.LecturerReport or EvaluatorRole.Reviewer &&
            !await db.Reports.AnyAsync(x => x.InternshipId == i.Id && x.Type == ReportType.FinalReport, ct);
        List<RubricCriterionScore> scores;
        if (noReport)
        {
            // Ngoại lệ: SV không nộp báo cáo -> điểm báo cáo bằng 0 kèm ghi chú.
            scores = template.Select(t => new RubricCriterionScore(t.Name, t.Weight, 0m)).ToList();
            r = r with { Comment = (r.Comment is null ? "" : r.Comment + " ") + "(SV không nộp báo cáo)" };
        }
        else
        {
            scores = [];
            foreach (var t in template)
            {
                var input = r.Criteria.FirstOrDefault(c => c.Name == t.Name);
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
        if (r.SignedFileAttachmentId is { } aid) { await files.GetAsync(aid, "evaluation", ct); e.SignedFileUrl = $"/api/files/{aid}"; }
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
            await notifier.NotifyRoleAsync(Role.Admin, "Có phiếu điểm mới", $"{i.Student.User.FullName} - {r.Role}", "EvaluationSubmitted", i.Id.ToString(), ct);
        }
        notifier.Audit(r.Submit ? "SubmitEvaluation" : "SaveEvaluationDraft", "Evaluation", e.Id, newValues: new { r.Role, total });
        await db.SaveChangesAsync(ct);
        return ToDto(e);
    }

    public async Task<IReadOnlyList<EvaluationDto>> ListAsync(Guid internshipId, CancellationToken ct)
    {
        var i = await internships.LoadForUserAsync(internshipId, ct, false);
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
        if (i.Status is not (InternshipStatus.Grading or InternshipStatus.Passed or InternshipStatus.Failed))
            throw new ConflictException("Chỉ chốt điểm khi đang ở giai đoạn chấm");
        if (i.IsScoreLocked) throw new ConflictException("Điểm đã chốt");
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
        var list = await db.Internships.Where(i => i.PeriodId == periodId && i.IsScoreLocked && !i.IsScorePublished).ToListAsync(ct);
        var now = clock.GetUtcNow().UtcDateTime;
        foreach (var i in list)
        {
            i.IsScorePublished = true; i.ScorePublishedAt = now;
            notifier.Notify(i.StudentId, "Công bố điểm thực tập", $"Điểm tổng kết: {i.FinalScore:0.0}", "ScorePublished", i.Id.ToString());
        }
        notifier.Audit("PublishScores", "InternshipPeriod", periodId, newValues: new { count = list.Count });
        await db.SaveChangesAsync(ct);
        return list.Count;
    }

    public async Task PublishOneAsync(Guid internshipId, CancellationToken ct)
    {
        var i = Guard.Found(await db.Internships.FirstOrDefaultAsync(x => x.Id == internshipId, ct), "Đăng ký thực tập");
        if (!i.IsScoreLocked) throw new ConflictException("Cần chốt điểm trước khi công bố");
        i.IsScorePublished = true; i.ScorePublishedAt = clock.GetUtcNow().UtcDateTime;
        notifier.Notify(i.StudentId, "Công bố điểm thực tập", $"Điểm tổng kết: {i.FinalScore:0.0}", "ScorePublished", i.Id.ToString());
        notifier.Audit("PublishScore", "Internship", i.Id);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>BR-15: mở khóa kèm lý do; lưu giá trị cũ. BR-19: điểm đã ghi chuỗi (có chứng nhận hiệu lực) thì phải thu hồi trước.</summary>
    public async Task UnlockAsync(Guid internshipId, UnlockRequest r, CancellationToken ct)
    {
        Guard.Require(!string.IsNullOrWhiteSpace(r.Reason), "Phải nhập lý do mở khóa");
        var i = Guard.Found(await db.Internships.Include(x => x.Evaluations).FirstOrDefaultAsync(x => x.Id == internshipId, ct), "Đăng ký thực tập");
        var certs = await db.BlockchainRecords.Where(b => b.InternshipId == i.Id && b.RecordType == BlockchainRecordType.Certificate &&
            b.Status != BlockchainRecordStatus.Revoked).CountAsync(ct);
        if (certs > 0)
            throw new ConflictException("Hồ sơ đã có chứng nhận số hiệu lực. Phải thu hồi chứng nhận trước khi mở khóa sửa điểm (BR-19); " +
                "sau khi công bố lại, chứng nhận mới sẽ tự liên kết với bản đã thu hồi.");
        var old = new { i.CompanyScore, i.ProcessScore, i.ReportScore, i.ReviewerScore, i.FinalScore, i.Status, i.IsScorePublished };
        i.IsScoreLocked = false; i.IsScorePublished = false; i.ScorePublishedAt = null; i.Status = InternshipStatus.Grading;
        foreach (var e in i.Evaluations.Where(e => e.IsLocked))
        {
            e.IsLocked = false; e.IsDraft = true; e.UnlockReason = r.Reason; e.UnlockedByUserId = me.UserId; e.UnlockedAt = clock.GetUtcNow().UtcDateTime;
        }
        notifier.Audit("UnlockScore", "Internship", i.Id, old, new { unlocked = true }, r.Reason);
        await db.SaveChangesAsync(ct);
    }
}
