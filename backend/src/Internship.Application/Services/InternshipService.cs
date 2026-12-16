using System.Text.Json;
using System.Text.RegularExpressions;
using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using InternshipEntity = Internship.Domain.Entities.Internship;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.Services;

public sealed record InternshipRequest(Guid PeriodId, InternshipSource Source, string? CompanyName, string? CompanyTaxCode,
    string? WorkAddress, string? PositionTitle, string? MentorName, string? MentorEmail, string? MentorPhone,
    DateTime? StartDate, DateTime? EndDate, string? AcceptanceLetterUrl, bool Submit, Guid? CompanyId = null);
public sealed record CompanyFeedbackDto(int Rating, string? Comment, DateTime SubmittedAt);
public sealed record InternshipDto(Guid Id, Guid PeriodId, string PeriodName, InternshipType Type, Guid StudentId, string StudentName,
    string StudentCode, string Major, Guid? CompanyId, string CompanyName, string? CompanyTaxCode, string WorkAddress, string PositionTitle,
    string MentorName, string MentorEmail, string? MentorPhone, string? AcceptanceLetterUrl, InternshipSource Source,
    InternshipStatus Status, DateTime StartDate, DateTime EndDate, Guid? LecturerId, string? LecturerName, Guid? ReviewerId,
    string? ReviewerName, string? ReviewNote, decimal? CompanyScore, decimal? ProcessScore, decimal? ReportScore,
    decimal? ReviewerScore, decimal? FinalScore, bool IsScorePublished, bool IsScoreLocked, int TotalWeeks, DateTime CreatedAt,
    string StudentClassName = "", int StudentCredits = 0, bool StudentHasPassedTtcs = false,
    string? EligibilityExceptionReason = null, string? CancellationReason = null, CompanyFeedbackDto? CompanyFeedback = null);
public sealed record InternshipFilter(Guid? PeriodId, InternshipStatus? Status, Guid? LecturerId, string? Q);
public sealed record ReviewRequest(string? Note, string? ExceptionReason);
public sealed record AssignRequest(Guid? LecturerId, Guid? ReviewerId);
public sealed record AssignCompanyRequest(Guid CompanyId, string? PositionTitle, string? MentorName, string? MentorEmail, string? MentorPhone);
public sealed record AutoAssignResult(int Assigned, int Unassigned);
public sealed record ChangeRequestDto(Guid Id, Guid InternshipId, string StudentName, ChangeRequestType Type, string Reason,
    ChangeRequestStatus Status, string? LecturerNote, string? AdminNote, DateTime CreatedAt,
    string? NewCompanyName = null, string? NewCompanyTaxCode = null, string? NewAddress = null);
public sealed record CreateChangeRequest(ChangeRequestType Type, string Reason, string? NewCompanyName, string? NewCompanyTaxCode, string? NewAddress);
public sealed record ChangeDecisionRequest(bool Approve, string? Note);
public sealed record InternshipAccessInfo(Guid Id, Guid StudentId, Guid? LecturerId, Guid? ReviewerId, Guid? CompanyId,
    InternshipStatus Status, DateTime StartDate, bool IsScorePublished);

public sealed class InternshipService(IAppDbContext db, ICurrentUserService me, Notifier notifier, PeriodService periods, TimeProvider clock)
{
    private static readonly Regex Email = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    private IQueryable<InternshipEntity> Full() => db.Internships.Include(i => i.Period).Include(i => i.Student).ThenInclude(s => s.User)
        .Include(i => i.Lecturer!).ThenInclude(l => l.User).Include(i => i.Reviewer!).ThenInclude(l => l.User);

    private static int ComputeTotalWeeks(DateTime startDate, DateTime endDate) =>
        Math.Max(1, (int)Math.Ceiling((endDate.Date - startDate.Date).TotalDays / 7.0));

    private IQueryable<InternshipDto> ProjectDtos(IQueryable<InternshipEntity> q) =>
        q.Select(i => new InternshipDto(
            i.Id, i.PeriodId, i.Period.Name, i.Period.Type, i.StudentId, i.Student.User.FullName,
            i.Student.StudentCode, i.Student.Major, i.CompanyId, i.CompanyName, i.CompanyTaxCode, i.WorkAddress, i.PositionTitle, i.MentorName,
            i.MentorEmail, i.MentorPhone, i.AcceptanceLetterUrl, i.Source, i.Status, i.StartDate, i.EndDate,
            i.LecturerId, i.Lecturer != null ? i.Lecturer.User.FullName : null,
            i.ReviewerId, i.Reviewer != null ? i.Reviewer.User.FullName : null,
            i.ReviewNote, i.CompanyScore, i.ProcessScore, i.ReportScore, i.ReviewerScore, i.FinalScore,
            i.IsScorePublished, i.IsScoreLocked, 0, i.CreatedAt,
            i.Student.ClassName, i.Student.Credits, i.Student.HasPassedTtcs,
            i.EligibilityExceptionReason, i.CancellationReason,
            db.CompanyFeedbacks
                .Where(f => f.InternshipId == i.Id)
                .OrderByDescending(f => f.CreatedAt)
                .Select(f => new CompanyFeedbackDto(f.Rating, f.Comment, f.CreatedAt))
                .FirstOrDefault()));

    public static InternshipDto ToDto(InternshipEntity i, CompanyFeedbackDto? feedback = null) => new(i.Id, i.PeriodId, i.Period.Name, i.Period.Type, i.StudentId, i.Student.User.FullName,
        i.Student.StudentCode, i.Student.Major, i.CompanyId, i.CompanyName, i.CompanyTaxCode, i.WorkAddress, i.PositionTitle, i.MentorName,
        i.MentorEmail, i.MentorPhone, i.AcceptanceLetterUrl, i.Source, i.Status, i.StartDate, i.EndDate, i.LecturerId, i.Lecturer?.User.FullName,
        i.ReviewerId, i.Reviewer?.User.FullName, i.ReviewNote, i.CompanyScore, i.ProcessScore, i.ReportScore, i.ReviewerScore, i.FinalScore,
        i.IsScorePublished, i.IsScoreLocked, i.TotalWeeks, i.CreatedAt,
        i.Student.ClassName, i.Student.Credits, i.Student.HasPassedTtcs,
        i.EligibilityExceptionReason, i.CancellationReason, feedback);

    /// <summary>SV chỉ thấy điểm sau khi công bố; NTD chỉ thấy phiếu của mình.</summary>
    private InternshipDto Mask(InternshipDto d) => me.Role switch
    {
        Role.Student when !d.IsScorePublished => d with { CompanyScore = null, ProcessScore = null, ReportScore = null, ReviewerScore = null, FinalScore = null },
        Role.CompanyMember => d with { ProcessScore = null, ReportScore = null, ReviewerScore = null, FinalScore = null },
        _ => d
    };

    /// <summary>Chuyển trạng thái theo thời gian: Approved → Active, Active → Grading.</summary>
    public async Task RefreshStatusesAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var canBulkUpdate = db is DbContext ef &&
            !string.Equals(ef.Database.ProviderName, "Microsoft.EntityFrameworkCore.InMemory", StringComparison.Ordinal);
        var needSave = false;

        // Chỉ lấy khóa + người nhận thông báo rồi cập nhật hàng loạt trên SQL Server (fallback tracked entities cho InMemory).
        var started = await db.Internships.AsNoTracking()
            .Where(i => i.Status == InternshipStatus.Approved && i.StartDate <= now && i.LecturerId != null)
            .Select(i => new { i.Id, i.StudentId })
            .ToListAsync(ct);
        if (started.Count > 0)
        {
            var ids = started.Select(i => i.Id).ToList();
            if (canBulkUpdate)
            {
                await db.Internships.Where(i => ids.Contains(i.Id)).ExecuteUpdateAsync(
                    s => s.SetProperty(i => i.Status, InternshipStatus.Active)
                          .SetProperty(i => i.UpdatedAt, now),
                    ct);
            }
            else
            {
                var rows = await db.Internships.Where(i => ids.Contains(i.Id)).ToListAsync(ct);
                foreach (var row in rows) { row.Status = InternshipStatus.Active; row.UpdatedAt = now; }
            }
            foreach (var i in started)
                notifier.Notify(i.StudentId, "Bắt đầu thực tập", "Kỳ thực tập của bạn đã bắt đầu.", "InternshipActive", i.Id.ToString());
            needSave = true;
        }

        var gradingPeriods = await db.Periods.AsNoTracking()
            .Where(p => p.ReportDeadline < now)
            .Select(p => p.Id)
            .ToListAsync(ct);
        if (gradingPeriods.Count > 0)
        {
            if (canBulkUpdate)
            {
                await db.Internships
                    .Where(i => i.Status == InternshipStatus.Active && gradingPeriods.Contains(i.PeriodId))
                    .ExecuteUpdateAsync(
                        s => s.SetProperty(i => i.Status, InternshipStatus.Grading)
                              .SetProperty(i => i.UpdatedAt, now),
                        ct);
            }
            else
            {
                var toGrade = await db.Internships
                    .Where(i => i.Status == InternshipStatus.Active && gradingPeriods.Contains(i.PeriodId))
                    .ToListAsync(ct);
                foreach (var row in toGrade) { row.Status = InternshipStatus.Grading; row.UpdatedAt = now; }
                if (toGrade.Count > 0) needSave = true;
            }
        }

        if (needSave) await db.SaveChangesAsync(ct);
    }

    private async Task EnsureCanAccessAsync(Guid studentId, Guid? lecturerId, Guid? reviewerId, Guid? companyId, InternshipStatus status, CancellationToken ct)
    {
        var uid = me.GetRequiredUserId();
        var ok = me.Role switch
        {
            Role.Admin => true,
            Role.Student => studentId == uid,
            Role.Lecturer => lecturerId == uid || reviewerId == uid,
            Role.CompanyMember => status != InternshipStatus.Draft && companyId != null && await notifier.CompanyIdOfAsync(uid, ct) == companyId,
            _ => false
        };
        if (!ok) throw new ForbiddenException("Bạn không có quyền truy cập hồ sơ thực tập này");
    }

    /// <summary>Kiểm tra nhanh quyền truy cập hồ sơ chỉ qua 1 tìm kiếm khóa chính, không JOIN nhiều bảng.</summary>
    public async Task<InternshipAccessInfo> AuthorizeReadAsync(Guid id, CancellationToken ct)
    {
        var info = Guard.Found(await db.Internships.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new InternshipAccessInfo(x.Id, x.StudentId, x.LecturerId, x.ReviewerId, x.CompanyId, x.Status, x.StartDate, x.IsScorePublished))
            .FirstOrDefaultAsync(ct), "Đăng ký thực tập");
        await EnsureCanAccessAsync(info.StudentId, info.LecturerId, info.ReviewerId, info.CompanyId, info.Status, ct);
        return info;
    }

    /// <summary>Kiểm tra quyền xem hồ sơ theo vai trò + bản ghi (US-GV-03, US-NTD-01).</summary>
    public async Task<InternshipEntity> LoadForUserAsync(Guid id, CancellationToken ct, bool tracking = true)
    {
        var q = tracking ? Full() : Full().AsNoTracking();
        var i = Guard.Found(await q.FirstOrDefaultAsync(x => x.Id == id, ct), "Đăng ký thực tập");
        await EnsureCanAccessAsync(i.StudentId, i.LecturerId, i.ReviewerId, i.CompanyId, i.Status, ct);
        return i;
    }

    public async Task<InternshipDto> GetAsync(Guid id, CancellationToken ct)
    {
        await RefreshStatusesAsync(ct);
        var dto = Guard.Found(await ProjectDtos(db.Internships.AsNoTracking().Where(x => x.Id == id)).FirstOrDefaultAsync(ct), "Đăng ký thực tập");
        await EnsureCanAccessAsync(dto.StudentId, dto.LecturerId, dto.ReviewerId, dto.CompanyId, dto.Status, ct);
        return Mask(dto with { TotalWeeks = ComputeTotalWeeks(dto.StartDate, dto.EndDate) });
    }

    /// <summary>Danh sách theo vai trò: SV (của mình), GV (SV phụ trách), NTD (SV của DN), Giáo vụ (tất cả).</summary>
    public async Task<PagedResult<InternshipDto>> ListAsync(InternshipFilter f, int page, int pageSize, CancellationToken ct)
    {
        await RefreshStatusesAsync(ct);
        var uid = me.GetRequiredUserId();
        var q = db.Internships.AsNoTracking();
        switch (me.Role)
        {
            case Role.Student: q = q.Where(i => i.StudentId == uid); break;
            case Role.Lecturer: q = q.Where(i => i.LecturerId == uid || i.ReviewerId == uid); break;
            case Role.CompanyMember:
                var cid = await notifier.CompanyIdOfAsync(uid, ct);
                q = q.Where(i => i.CompanyId == cid && i.Status != InternshipStatus.Draft); break;
            case Role.Admin:
                break;
            default:
                throw new ForbiddenException("Vai trò không có quyền xem danh sách thực tập");
        }
        if (f.PeriodId.HasValue) q = q.Where(i => i.PeriodId == f.PeriodId);
        if (f.Status.HasValue) q = q.Where(i => i.Status == f.Status);
        if (f.LecturerId.HasValue) q = q.Where(i => i.LecturerId == f.LecturerId);
        if (!string.IsNullOrWhiteSpace(f.Q))
            q = q.Where(i => i.Student.User.FullName.Contains(f.Q) || i.Student.StudentCode.Contains(f.Q) || i.CompanyName.Contains(f.Q));
        var p = await ProjectDtos(q.OrderByDescending(i => i.CreatedAt)).ToPagedAsync(page, pageSize, ct);
        return new PagedResult<InternshipDto>(
            p.Items.Select(x => Mask(x with { TotalWeeks = ComputeTotalWeeks(x.StartDate, x.EndDate) })).ToList(),
            p.Total, p.Page, p.PageSize);
    }

    /// <summary>UC-SV-01 (tạo / sửa nháp / gửi).</summary>
    public async Task<InternshipDto> SaveAsync(Guid? id, InternshipRequest r, CancellationToken ct)
    {
        var sid = me.GetRequiredUserId();
        var student = Guard.Found(await db.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.UserId == sid, ct), "Hồ sơ sinh viên");
        var period = Guard.Found(await db.Periods.FindAsync([r.PeriodId], ct), "Đợt thực tập");
        var now = clock.GetUtcNow().UtcDateTime;
        if (r.Source == InternshipSource.SystemOffer) throw new BadRequestException("Đề nghị trên hệ thống được tạo tự động khi bạn xác nhận đề nghị");

        InternshipEntity i;
        if (id is null)
        {
            var dup = await db.Internships.AnyAsync(x => x.StudentId == sid && x.PeriodId == r.PeriodId &&
                x.Status != InternshipStatus.Rejected && x.Status != InternshipStatus.Cancelled, ct);
            if (dup) throw new ConflictException("Bạn đã có đăng ký hiệu lực trong đợt này (BR-01)");
            i = new InternshipEntity { PeriodId = r.PeriodId, StudentId = sid };
            db.Internships.Add(i);
        }
        else
        {
            i = Guard.Found(await db.Internships.FirstOrDefaultAsync(x => x.Id == id && x.StudentId == sid, ct), "Đăng ký thực tập");
            if (i.PeriodId != r.PeriodId) throw new BadRequestException("Không thể thay đổi đợt thực tập của hồ sơ hiện có");
            if (i.Status is not (InternshipStatus.Draft or InternshipStatus.NeedsRevision)) throw new ConflictException("Đăng ký không còn ở trạng thái chỉnh sửa được");
        }

        i.Source = r.Source;
        i.CompanyId = null;
        if (r.CompanyId is { } companyId)
        {
            var company = Guard.Found(await db.Companies.FirstOrDefaultAsync(c => c.Id == companyId, ct), "Doanh nghiệp");
            if (company.VerifyStatus != CompanyVerifyStatus.Verified)
                throw new ConflictException("Doanh nghiệp chưa được xác thực");
            i.CompanyId = company.Id;
            i.CompanyName = company.Name;
            i.CompanyTaxCode = company.TaxCode;
            i.WorkAddress = company.Address;
        }
        else
        {
            i.CompanyName = r.CompanyName?.Trim() ?? "";
            i.CompanyTaxCode = r.CompanyTaxCode?.Trim();
            i.WorkAddress = r.WorkAddress?.Trim() ?? "";
        }
        i.PositionTitle = r.PositionTitle?.Trim() ?? ""; i.MentorName = r.MentorName?.Trim() ?? ""; i.MentorEmail = r.MentorEmail?.Trim() ?? "";
        i.MentorPhone = r.MentorPhone;
        if (!string.IsNullOrWhiteSpace(r.AcceptanceLetterUrl)) i.AcceptanceLetterUrl = r.AcceptanceLetterUrl;
        i.StartDate = (r.StartDate ?? period.StartDate).ToUniversalTime(); i.EndDate = (r.EndDate ?? period.EndDate).ToUniversalTime();
        i.UpdatedAt = now;

        if (r.Submit)
        {
            if (period.Status != PeriodStatus.Open || now < period.RegisterStart || now > period.RegisterEnd)
                throw new ConflictException("Đợt không trong thời gian đăng ký");
            var elig = await periods.CheckEligibilityAsync(sid, r.PeriodId, ct);
            var reasons = elig.Reasons.Where(x => !x.StartsWith("Đã có đăng ký")).ToList();
            if (reasons.Count > 0 && string.IsNullOrWhiteSpace(i.EligibilityExceptionReason))
                throw new BadRequestException("Không đủ điều kiện: " + string.Join("; ", reasons));
            Validate(i, period, student);
            i.Status = InternshipStatus.Pending;
            await notifier.NotifyRoleAsync(Role.Admin, "Đăng ký thực tập chờ duyệt", $"{student.User.FullName} ({student.StudentCode})", "InternshipPending", i.Id.ToString(), ct);
        }
        else i.Status = i.Status == InternshipStatus.NeedsRevision ? InternshipStatus.NeedsRevision : InternshipStatus.Draft;

        await db.SaveChangesAsync(ct);
        return Mask(ToDto(await Full().AsNoTracking().FirstAsync(x => x.Id == i.Id, ct)));
    }

    /// <summary>Ràng buộc form đăng ký (BA 4.4).</summary>
    private static void Validate(InternshipEntity i, InternshipPeriod period, StudentProfile student)
    {
        var cfg = period.GetConfig();
        var self = i.Source == InternshipSource.SelfFound;
        if (i.Source == InternshipSource.FacultyAssigned)
        {
            // Đề nghị Khoa phân công: chưa cần nơi thực tập.
            i.StartDate = period.StartDate; i.EndDate = period.EndDate;
            return;
        }
        Guard.Require(!string.IsNullOrWhiteSpace(i.CompanyName), "Thiếu tên doanh nghiệp");
        Guard.Require(!self || Regex.IsMatch(i.CompanyTaxCode ?? "", @"^\d{10}(\d{3})?$"), "Mã số thuế phải gồm 10 hoặc 13 chữ số");
        Guard.Require(!string.IsNullOrWhiteSpace(i.WorkAddress) && i.WorkAddress.Length <= 255, "Địa chỉ thực tập bắt buộc, tối đa 255 ký tự");
        Guard.Require(!string.IsNullOrWhiteSpace(i.MentorName), "Thiếu họ tên mentor");
        Guard.Require(Email.IsMatch(i.MentorEmail), "Email mentor không hợp lệ");
        Guard.Require(!string.Equals(i.MentorEmail, student.User.Email, StringComparison.OrdinalIgnoreCase), "Email mentor phải khác email sinh viên");
        Guard.Require(!self || !string.IsNullOrWhiteSpace(i.AcceptanceLetterUrl), "Cần tải lên giấy tiếp nhận");
        Guard.Require(i.StartDate >= period.StartDate.Date && i.EndDate <= period.EndDate.Date.AddDays(1), "Thời gian thực tập phải nằm trong khung của đợt");
        var weeks = (i.EndDate.Date - i.StartDate.Date).TotalDays / 7.0;
        Guard.Require(weeks >= cfg.MinDurationWeeks - 0.15 && weeks <= cfg.MaxDurationWeeks + 0.15,
            $"Thời lượng thực tập phải từ {cfg.MinDurationWeeks} đến {cfg.MaxDurationWeeks} tuần");
    }

    // ---- Giáo vụ (AD-04, AD-05) ----
    public async Task<InternshipDto> ApproveAsync(Guid id, ReviewRequest r, CancellationToken ct)
    {
        var i = await Full().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Đăng ký không tồn tại");
        if (i.Status != InternshipStatus.Pending) throw new ConflictException("Chỉ đăng ký chờ duyệt mới duyệt được");
        if (!string.IsNullOrWhiteSpace(r.ExceptionReason))
        {
            i.EligibilityExceptionReason = r.ExceptionReason;
            notifier.Audit("EligibilityException", "Internship", i.Id, reason: r.ExceptionReason);
        }
        else
        {
            var elig = await periods.CheckEligibilityAsync(i.StudentId, i.PeriodId, ct);
            var reasons = elig.Reasons.Where(x => !x.StartsWith("Đã có đăng ký")).ToList();
            if (reasons.Count > 0 && string.IsNullOrWhiteSpace(i.EligibilityExceptionReason))
                throw new BadRequestException("SV chưa đủ điều kiện (BR-02): " + string.Join("; ", reasons) + ". Nhập lý do ngoại lệ để duyệt.");
        }
        i.Status = InternshipStatus.Approved; i.ReviewNote = r.Note; i.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        notifier.Notify(i.StudentId, "Đăng ký thực tập được duyệt", r.Note ?? "Giáo vụ đã duyệt đăng ký của bạn.", "InternshipApproved", i.Id.ToString());
        notifier.Audit("ApproveInternship", "Internship", i.Id, reason: r.Note);
        await db.SaveChangesAsync(ct);
        if (i.LecturerId != null && i.StartDate <= clock.GetUtcNow().UtcDateTime)
        {
            await RefreshStatusesAsync(ct);
            return ToDto(await Full().AsNoTracking().FirstAsync(x => x.Id == id, ct));
        }
        return ToDto(i);
    }

    public async Task<int> ApproveBatchAsync(IReadOnlyList<Guid> ids, CancellationToken ct)
    {
        int ok = 0;
        foreach (var id in ids)
        {
            try { await ApproveAsync(id, new ReviewRequest(null, null), ct); ok++; }
            catch (Exception e) when (e is BadRequestException or ConflictException or NotFoundException) { }
        }
        return ok;
    }

    public async Task<InternshipDto> RejectAsync(Guid id, ReviewRequest r, bool needsRevision, CancellationToken ct)
    {
        Guard.Require(!string.IsNullOrWhiteSpace(r.Note), "Phải nhập lý do");
        var i = await Full().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Đăng ký không tồn tại");
        if (i.Status != InternshipStatus.Pending) throw new ConflictException("Chỉ đăng ký chờ duyệt mới xử lý được");
        i.Status = needsRevision ? InternshipStatus.NeedsRevision : InternshipStatus.Rejected;
        i.ReviewNote = r.Note;
        i.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        if (!needsRevision) await ReleaseJobQuotaIfOfferAsync(i, ct);
        notifier.Notify(i.StudentId, needsRevision ? "Đăng ký cần bổ sung" : "Đăng ký bị từ chối", r.Note!, "InternshipReviewed", i.Id.ToString());
        notifier.Audit(needsRevision ? "RequestRevision" : "RejectInternship", "Internship", i.Id, reason: r.Note);
        await db.SaveChangesAsync(ct);
        return ToDto(i);
    }

    /// <summary>BR-09, BR-10, BR-26: GVHD tối đa N SV/đợt; GVPB khác GVHD và không vượt trần phản biện.</summary>
    public async Task<InternshipDto> AssignAsync(Guid id, AssignRequest r, CancellationToken ct)
    {
        var i = await Full().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Đăng ký không tồn tại");
        if (i.Status is InternshipStatus.Draft or InternshipStatus.Rejected or InternshipStatus.Cancelled or InternshipStatus.Passed or InternshipStatus.Failed)
            throw new ConflictException("Không thể phân công cho đăng ký ở trạng thái này");
        Guard.Require(r.LecturerId.HasValue || r.ReviewerId.HasValue, "Cần chọn giảng viên hướng dẫn hoặc giảng viên phản biện");
        var lecturerId = r.LecturerId ?? i.LecturerId;
        var reviewerId = r.ReviewerId ?? i.ReviewerId;
        if (lecturerId is not null && reviewerId == lecturerId) throw new BadRequestException("GVPB phải khác GVHD (BR-10)");
        if (r.LecturerId is { } lid && lid != i.LecturerId)
        {
            var lec = Guard.Found(await db.Lecturers.Include(l => l.User).FirstOrDefaultAsync(l => l.UserId == lid, ct), "Giảng viên");
            var max = Math.Min(lec.MaxStudents, i.Period.GetConfig().MaxStudentsPerLecturer);
            var count = await db.Internships.CountAsync(x => x.LecturerId == lid && x.PeriodId == i.PeriodId && x.Id != i.Id
                && x.Status != InternshipStatus.Cancelled && x.Status != InternshipStatus.Rejected, ct);
            if (count >= max) throw new ConflictException($"GVHD đã đủ {max} sinh viên trong đợt (BR-09)");
            notifier.Notify(lid, "Phân công hướng dẫn", $"Bạn được phân công hướng dẫn {i.Student.User.FullName}.", "Assigned", i.Id.ToString());
            notifier.Notify(i.StudentId, "Phân công giảng viên", $"GVHD của bạn: {lec.User.FullName} ({lec.LecturerCode})", "Assigned", i.Id.ToString());
        }
        if (r.ReviewerId is { } rid && rid != i.ReviewerId)
        {
            Guard.Found(await db.Lecturers.FirstOrDefaultAsync(l => l.UserId == rid, ct), "Giảng viên phản biện");
            var maxRev = i.Period.GetConfig().MaxReviewStudents;
            var revCount = await db.Internships.CountAsync(x => x.ReviewerId == rid && x.PeriodId == i.PeriodId && x.Id != i.Id
                && x.Status != InternshipStatus.Cancelled && x.Status != InternshipStatus.Rejected, ct);
            if (revCount >= maxRev) throw new ConflictException($"GVPB đã đủ {maxRev} sinh viên trong đợt (BR-26)");
            notifier.Notify(rid, "Phân công phản biện", $"Bạn được phân công phản biện {i.Student.User.FullName}.", "Assigned", i.Id.ToString());
        }
        i.LecturerId = lecturerId; i.ReviewerId = reviewerId; i.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        notifier.Audit("AssignLecturer", "Internship", i.Id, newValues: new { lecturerId, reviewerId });
        await db.SaveChangesAsync(ct);
        if (i.Status == InternshipStatus.Approved && i.LecturerId != null && i.StartDate <= clock.GetUtcNow().UtcDateTime)
            await RefreshStatusesAsync(ct);
        var dto = await ProjectDtos(db.Internships.AsNoTracking().Where(x => x.Id == id)).FirstAsync(ct);
        return dto with { TotalWeeks = ComputeTotalWeeks(dto.StartDate, dto.EndDate) };
    }

    /// <summary>AD-05: tự chia đều theo chuyên ngành (ưu tiên GV có chuyên môn khớp, ít SV nhất).</summary>
    public async Task<AutoAssignResult> AutoAssignAsync(Guid periodId, CancellationToken ct)
    {
        var period = Guard.Found(await db.Periods.FindAsync([periodId], ct), "Đợt thực tập");
        var max = period.GetConfig().MaxStudentsPerLecturer;
        var lecturers = await db.Lecturers.Include(l => l.User).ToListAsync(ct);
        var load = await db.Internships.Where(i => i.PeriodId == periodId && i.LecturerId != null && i.Status != InternshipStatus.Cancelled && i.Status != InternshipStatus.Rejected)
            .GroupBy(i => i.LecturerId!.Value).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        var todo = await Full().Where(i => i.PeriodId == periodId && i.LecturerId == null &&
            (i.Status == InternshipStatus.Approved || i.Status == InternshipStatus.Pending)).ToListAsync(ct);
        int assigned = 0;
        var now = clock.GetUtcNow().UtcDateTime;
        foreach (var i in todo)
        {
            var best = lecturers.Where(l => l.UserId != i.ReviewerId && load.GetValueOrDefault(l.UserId) < Math.Min(l.MaxStudents, max))
                .OrderByDescending(l => l.Specialization != null && i.Student.Major.Contains(l.Specialization, StringComparison.OrdinalIgnoreCase))
                .ThenBy(l => load.GetValueOrDefault(l.UserId)).FirstOrDefault();
            if (best is null) continue;
            i.LecturerId = best.UserId; i.UpdatedAt = now; load[best.UserId] = load.GetValueOrDefault(best.UserId) + 1; assigned++;
            notifier.Notify(best.UserId, "Phân công hướng dẫn", $"Bạn được phân công hướng dẫn {i.Student.User.FullName}.", "Assigned", i.Id.ToString());
            notifier.Notify(i.StudentId, "Phân công giảng viên", $"GVHD của bạn: {best.User.FullName}", "Assigned", i.Id.ToString());
        }
        await db.SaveChangesAsync(ct);
        if (assigned > 0) await RefreshStatusesAsync(ct);
        return new AutoAssignResult(assigned, todo.Count - assigned);
    }

    /// <summary>AD: Giáo vụ gán doanh nghiệp đã xác thực cho hồ sơ đề nghị Khoa phân công.</summary>
    public async Task<InternshipDto> AssignCompanyAsync(Guid id, AssignCompanyRequest r, CancellationToken ct)
    {
        var i = await Full().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Đăng ký không tồn tại");
        if (i.Status is InternshipStatus.Passed or InternshipStatus.Failed or InternshipStatus.Rejected or InternshipStatus.Cancelled)
            throw new ConflictException("Đăng ký đã kết thúc");
        var company = Guard.Found(await db.Companies.FirstOrDefaultAsync(c => c.Id == r.CompanyId, ct), "Doanh nghiệp");
        if (company.VerifyStatus != CompanyVerifyStatus.Verified)
            throw new ConflictException("Doanh nghiệp chưa được xác thực");

        if (i.CompanyId != company.Id)
        {
            await ReleaseJobQuotaIfOfferAsync(i, ct);
            i.ApplicationId = null;
            i.MentorUserId = null;
        }
        i.CompanyId = company.Id;
        i.CompanyName = company.Name;
        i.CompanyTaxCode = company.TaxCode;
        i.WorkAddress = company.Address;
        i.PositionTitle = !string.IsNullOrWhiteSpace(r.PositionTitle)
            ? r.PositionTitle.Trim()
            : (!string.IsNullOrWhiteSpace(i.PositionTitle) ? i.PositionTitle : "Thực tập sinh");
        i.MentorName = !string.IsNullOrWhiteSpace(r.MentorName)
            ? r.MentorName.Trim()
            : (!string.IsNullOrWhiteSpace(i.MentorName) ? i.MentorName : company.RepresentativeName);
        i.MentorEmail = !string.IsNullOrWhiteSpace(r.MentorEmail)
            ? r.MentorEmail.Trim()
            : (!string.IsNullOrWhiteSpace(i.MentorEmail) ? i.MentorEmail : company.ContactEmail);
        i.MentorPhone = !string.IsNullOrWhiteSpace(r.MentorPhone)
            ? r.MentorPhone.Trim()
            : (i.MentorPhone ?? company.ContactPhone);
        i.UpdatedAt = clock.GetUtcNow().UtcDateTime;

        notifier.Notify(i.StudentId, "Đã phân công doanh nghiệp", $"Khoa đã phân công bạn thực tập tại {company.Name}.", "CompanyAssigned", i.Id.ToString());
        notifier.Audit("AssignCompany", "Internship", i.Id, newValues: new { company.Id, company.Name, i.PositionTitle });
        await db.SaveChangesAsync(ct);
        var dto = await ProjectDtos(db.Internships.AsNoTracking().Where(x => x.Id == id)).FirstAsync(ct);
        return dto with { TotalWeeks = ComputeTotalWeeks(dto.StartDate, dto.EndDate) };
    }

    /// <summary>NTD: gán mentor là thành viên doanh nghiệp.</summary>
    public async Task AssignMentorAsync(Guid id, Guid mentorUserId, CancellationToken ct)
    {
        var i = await LoadForUserAsync(id, ct);
        if (i.Status is InternshipStatus.Rejected or InternshipStatus.Cancelled or InternshipStatus.Passed or InternshipStatus.Failed)
            throw new ConflictException("Không thể gán mentor cho hồ sơ đã kết thúc");
        var cid = await notifier.CompanyIdOfAsync(me.GetRequiredUserId(), ct);
        if (me.Role != Role.CompanyMember || i.CompanyId != cid) throw new ForbiddenException("Chỉ doanh nghiệp tiếp nhận mới gán mentor");
        var m = Guard.Found(await db.CompanyMembers.Include(x => x.User).FirstOrDefaultAsync(x => x.UserId == mentorUserId && x.CompanyId == cid, ct), "Mentor");
        i.MentorUserId = m.UserId; i.MentorName = m.User.FullName; i.MentorEmail = m.User.Email;
        i.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
    }

    public async Task CancelAsync(Guid id, string reason, CancellationToken ct)
    {
        Guard.Require(!string.IsNullOrWhiteSpace(reason), "Phải nhập lý do");
        var i = Guard.Found(await db.Internships.FirstOrDefaultAsync(x => x.Id == id, ct), "Đăng ký thực tập");
        if (i.Status is InternshipStatus.Passed or InternshipStatus.Failed or InternshipStatus.Cancelled or InternshipStatus.Rejected)
            throw new ConflictException("Đăng ký đã kết thúc");
        await ApplyCancellationAsync(i, reason, ct);
        await db.SaveChangesAsync(ct);
    }

    private async Task ApplyCancellationAsync(InternshipEntity i, string reason, CancellationToken ct)
    {
        i.Status = InternshipStatus.Cancelled;
        i.CancellationReason = reason;
        i.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        await ReleaseJobQuotaIfOfferAsync(i, ct);
        notifier.Notify(i.StudentId, "Đăng ký thực tập đã hủy", reason, "InternshipCancelled", i.Id.ToString());
        notifier.Audit("CancelInternship", "Internship", i.Id, reason: reason);
    }

    /// <summary>BR-22: hoàn lại chỉ tiêu tin tuyển dụng nếu hồ sơ từ Offer bị từ chối/hủy; chỉ mở lại nếu tin còn hạn.</summary>
    private async Task ReleaseJobQuotaIfOfferAsync(InternshipEntity i, CancellationToken ct)
    {
        if (i.ApplicationId is not { } aid) return;
        var post = await db.Applications.Where(a => a.Id == aid).Select(a => a.JobPost).FirstOrDefaultAsync(ct);
        if (post is null) return;
        if (post.AcceptedCount > 0) post.AcceptedCount--;
        if (post.Status == JobPostStatus.QuotaReached)
        {
            post.Status = post.Deadline >= clock.GetUtcNow().UtcDateTime
                ? JobPostStatus.Open
                : JobPostStatus.Expired;
        }
    }

    /// <summary>Danh sách SV hết hạn mà chưa có đăng ký (cần Khoa xử lý).</summary>
    public async Task<IReadOnlyList<object>> UnregisteredAsync(Guid periodId, CancellationToken ct)
    {
        var registered = db.Internships.Where(i => i.PeriodId == periodId && i.Status != InternshipStatus.Cancelled && i.Status != InternshipStatus.Rejected).Select(i => i.StudentId);
        return await db.Students.AsNoTracking().Where(s => !registered.Contains(s.UserId))
            .Select(s => (object)new { s.UserId, s.StudentCode, s.User.FullName, s.Major, s.Credits }).ToListAsync(ct);
    }

    // ---- SV-13 / BR-13 ----
    public async Task<ChangeRequestDto> CreateChangeRequestAsync(Guid internshipId, CreateChangeRequest r, CancellationToken ct)
    {
        var sid = me.GetRequiredUserId();
        var i = Guard.Found(await Full().FirstOrDefaultAsync(x => x.Id == internshipId && x.StudentId == sid, ct), "Đăng ký thực tập");
        Guard.Require(!string.IsNullOrWhiteSpace(r.Reason), "Phải nhập lý do");
        if (i.Status is not (InternshipStatus.Approved or InternshipStatus.Active)) throw new ConflictException("Chỉ đăng ký đã duyệt hoặc đang thực tập mới xin đổi/hủy được");
        if (r.Type == ChangeRequestType.ChangeCompany)
        {
            Guard.Require(!string.IsNullOrWhiteSpace(r.NewCompanyName), "Phải nhập tên doanh nghiệp mới");
            if (!string.IsNullOrWhiteSpace(r.NewCompanyTaxCode))
                Guard.Require(Regex.IsMatch(r.NewCompanyTaxCode.Trim(), @"^\d{10}(\d{3})?$"), "Mã số thuế mới phải gồm 10 hoặc 13 chữ số");
            if (!string.IsNullOrWhiteSpace(r.NewAddress))
                Guard.Require(r.NewAddress.Trim().Length <= 255, "Địa chỉ mới tối đa 255 ký tự");
            var weeks = i.Period.GetConfig().ChangeCompanyWindowWeeks;
            if (clock.GetUtcNow().UtcDateTime > i.StartDate.AddDays(weeks * 7))
                throw new ConflictException($"Chỉ được đổi nơi thực tập trong {weeks} tuần đầu (BR-13)");
        }
        if (await db.ChangeRequests.AnyAsync(c => c.InternshipId == i.Id && (c.Status == ChangeRequestStatus.Pending || c.Status == ChangeRequestStatus.LecturerApproved), ct))
            throw new ConflictException("Đã có yêu cầu đang chờ xử lý");
        var cr = new ChangeRequest
        {
            InternshipId = i.Id, RequestedByUserId = sid, Type = r.Type, Reason = r.Reason,
            PayloadJson = JsonSerializer.Serialize(new { r.NewCompanyName, r.NewCompanyTaxCode, r.NewAddress }, WebJson)
        };
        db.ChangeRequests.Add(cr);
        if (i.LecturerId is { } l) notifier.Notify(l, "Yêu cầu đổi/hủy thực tập", $"{i.Student.User.FullName}: {r.Reason}", "ChangeRequest", cr.Id.ToString());
        await notifier.NotifyRoleAsync(Role.Admin, "Yêu cầu đổi/hủy thực tập", $"{i.Student.User.FullName}: {r.Reason}", "ChangeRequest", cr.Id.ToString(), ct);
        await db.SaveChangesAsync(ct);
        return new ChangeRequestDto(cr.Id, i.Id, i.Student.User.FullName, cr.Type, cr.Reason, cr.Status, null, null, cr.CreatedAt,
            r.NewCompanyName, r.NewCompanyTaxCode, r.NewAddress);
    }

    public async Task<IReadOnlyList<ChangeRequestDto>> ListChangeRequestsAsync(CancellationToken ct)
    {
        var uid = me.GetRequiredUserId();
        var q = db.ChangeRequests.AsNoTracking();
        switch (me.Role)
        {
            case Role.Student: q = q.Where(c => c.Internship.StudentId == uid); break;
            case Role.Lecturer: q = q.Where(c => c.Internship.LecturerId == uid); break;
            case Role.Admin: break;
            default: throw new ForbiddenException("Bạn không có quyền xem danh sách yêu cầu đổi/hủy");
        }
        var rows = await q.OrderByDescending(c => c.CreatedAt)
            .Select(c => new
            {
                c.Id, c.InternshipId, StudentName = c.Internship.Student.User.FullName,
                c.Type, c.Reason, c.Status, c.LecturerNote, c.AdminNote, c.CreatedAt, c.PayloadJson
            })
            .ToListAsync(ct);
        return rows.Select(c =>
        {
            var (name, tax, addr) = ParseChangePayload(c.PayloadJson);
            return new ChangeRequestDto(c.Id, c.InternshipId, c.StudentName, c.Type, c.Reason,
                c.Status, c.LecturerNote, c.AdminNote, c.CreatedAt, name, tax, addr);
        }).ToList();
    }

    public async Task DecideChangeRequestAsync(Guid id, ChangeDecisionRequest d, CancellationToken ct)
    {
        var c = Guard.Found(await db.ChangeRequests.Include(x => x.Internship).FirstOrDefaultAsync(x => x.Id == id, ct), "Yêu cầu");
        var now = clock.GetUtcNow().UtcDateTime;
        if (me.Role == Role.Lecturer)
        {
            if (c.Internship.LecturerId != me.UserId) throw new ForbiddenException("Không phải sinh viên của bạn");
            if (c.Status != ChangeRequestStatus.Pending) throw new ConflictException("Yêu cầu đã được xử lý");
            c.LecturerApprovedByUserId = me.UserId; c.LecturerApprovedAt = now; c.LecturerNote = d.Note;
            c.Status = d.Approve ? ChangeRequestStatus.LecturerApproved : ChangeRequestStatus.Rejected;
        }
        else
        {
            if (c.Status is ChangeRequestStatus.Approved or ChangeRequestStatus.Rejected) throw new ConflictException("Yêu cầu đã được xử lý");
            if (d.Approve && c.Internship.Status is not (InternshipStatus.Approved or InternshipStatus.Active))
                throw new ConflictException("Hồ sơ thực tập không còn ở trạng thái cho phép đổi hoặc hủy");
            if (d.Approve && c.Type == ChangeRequestType.ChangeCompany && c.Internship.LecturerId is not null && c.Status != ChangeRequestStatus.LecturerApproved)
                throw new ConflictException("Cần GVHD duyệt trước (BR-13)");
            c.AdminProcessedByUserId = me.UserId; c.AdminProcessedAt = now; c.AdminNote = d.Note;
            c.Status = d.Approve ? ChangeRequestStatus.Approved : ChangeRequestStatus.Rejected;
            if (d.Approve) await ApplyChangeAsync(c, ct);
        }
        notifier.Notify(c.RequestedByUserId, "Kết quả yêu cầu", d.Approve ? "Yêu cầu được chấp thuận" : $"Yêu cầu bị từ chối: {d.Note}", "ChangeRequestResult", c.Id.ToString());
        notifier.Audit("DecideChangeRequest", "ChangeRequest", c.Id, newValues: new { c.Status }, reason: d.Note);
        await db.SaveChangesAsync(ct);
    }

    private async Task ApplyChangeAsync(ChangeRequest c, CancellationToken ct)
    {
        var i = c.Internship;
        if (c.Type == ChangeRequestType.CancelInternship) { await ApplyCancellationAsync(i, c.Reason, ct); return; }
        // Đổi nơi: giữ nhật ký cũ, hoàn chỉ tiêu Offer cũ (BR-22) nếu có và cập nhật thông tin nơi mới (hỗ trợ cả camelCase và PascalCase).
        await ReleaseJobQuotaIfOfferAsync(i, ct);
        var (name, tax, addr) = ParseChangePayload(c.PayloadJson);
        if (!string.IsNullOrWhiteSpace(name)) i.CompanyName = name.Trim();
        if (!string.IsNullOrWhiteSpace(tax)) i.CompanyTaxCode = tax.Trim();
        if (!string.IsNullOrWhiteSpace(addr)) i.WorkAddress = addr.Trim();
        i.CompanyId = null; i.ApplicationId = null; i.MentorUserId = null; i.Source = InternshipSource.SelfFound;
        i.UpdatedAt = clock.GetUtcNow().UtcDateTime;
    }

    private static (string? CompanyName, string? TaxCode, string? Address) ParseChangePayload(string? payloadJson)
    {
        if (string.IsNullOrWhiteSpace(payloadJson)) return (null, null, null);
        try
        {
            using var doc = JsonDocument.Parse(payloadJson);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return (null, null, null);
            return (ReadString(root, "newCompanyName", "NewCompanyName"),
                ReadString(root, "newCompanyTaxCode", "NewCompanyTaxCode"),
                ReadString(root, "newAddress", "NewAddress"));
        }
        catch (JsonException)
        {
            return (null, null, null);
        }

        static string? ReadString(JsonElement obj, string camel, string pascal) =>
            (obj.TryGetProperty(camel, out var v) || obj.TryGetProperty(pascal, out v)) && v.ValueKind == JsonValueKind.String
                ? v.GetString()
                : null;
    }
}
