using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.Services;

public sealed record PeriodRequest(string Name, InternshipType Type, DateTime RegisterStart, DateTime RegisterEnd,
    DateTime StartDate, DateTime EndDate, DateTime ReportDeadline, DateTime GradingDeadline, PeriodConfig? Config);
public sealed record PeriodDto(Guid Id, string Name, InternshipType Type, PeriodStatus Status, DateTime RegisterStart,
    DateTime RegisterEnd, DateTime StartDate, DateTime EndDate, DateTime ReportDeadline, DateTime GradingDeadline,
    PeriodConfig Config);
public sealed record EligibilityResult(bool Eligible, IReadOnlyList<string> Reasons);

public sealed class PeriodService(IAppDbContext db, Notifier notifier, TimeProvider clock, ICurrentUserService me)
{
    public static PeriodDto ToDto(InternshipPeriod p) => new(p.Id, p.Name, p.Type, p.Status, Utc(p.RegisterStart),
        Utc(p.RegisterEnd), Utc(p.StartDate), Utc(p.EndDate), Utc(p.ReportDeadline), Utc(p.GradingDeadline), p.GetConfig());

    private static DateTime Utc(DateTime value) =>
        value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc);

    public async Task<IReadOnlyList<PeriodDto>> ListAsync(PeriodStatus? status, CancellationToken ct)
    {
        var q = db.Periods.AsNoTracking().AsQueryable();
        if (me.Role is not Role.Admin) q = q.Where(p => p.Status != PeriodStatus.Draft);
        if (status.HasValue) q = q.Where(p => p.Status == status);
        return (await q.OrderByDescending(p => p.StartDate).ToListAsync(ct)).Select(ToDto).ToList();
    }

    public async Task<IReadOnlyList<PeriodDto>> ListPublicAsync(CancellationToken ct) =>
        (await db.Periods.AsNoTracking().Where(p => p.Status != PeriodStatus.Draft)
            .OrderByDescending(p => p.StartDate).ToListAsync(ct)).Select(ToDto).ToList();

    public async Task<PeriodDto> GetAsync(Guid id, CancellationToken ct) => ToDto(await GetVisiblePeriodAsync(id, ct));

    private async Task<InternshipPeriod> GetVisiblePeriodAsync(Guid id, CancellationToken ct)
    {
        var query = db.Periods.AsNoTracking();
        if (me.Role is not Role.Admin) query = query.Where(p => p.Status != PeriodStatus.Draft);
        return Guard.Found(await query.FirstOrDefaultAsync(p => p.Id == id, ct), "Đợt thực tập");
    }

    public async Task<PeriodDto> CreateAsync(PeriodRequest r, CancellationToken ct)
    {
        var p = new InternshipPeriod();
        Apply(p, r);
        db.Periods.Add(p);
        notifier.Audit("CreatePeriod", "InternshipPeriod", p.Id);
        await db.SaveChangesAsync(ct);
        return ToDto(p);
    }

    public async Task<PeriodDto> UpdateAsync(Guid id, PeriodRequest r, CancellationToken ct)
    {
        var p = Guard.Found(await db.Periods.FindAsync([id], ct), "Đợt thực tập");
        if (p.Status == PeriodStatus.Closed) throw new ConflictException("Đợt đã đóng, không thể sửa");
        Apply(p, r);
        p.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        notifier.Audit("UpdatePeriod", "InternshipPeriod", p.Id);
        await db.SaveChangesAsync(ct);
        return ToDto(p);
    }

    public async Task OpenAsync(Guid id, CancellationToken ct)
    {
        var p = Guard.Found(await db.Periods.FindAsync([id], ct), "Đợt thực tập");
        if (p.Status != PeriodStatus.Draft) throw new ConflictException("Chỉ đợt nháp mới mở được");
        p.Status = PeriodStatus.Open;
        p.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        foreach (var role in new[] { Role.Student, Role.Lecturer, Role.CompanyMember })
            await notifier.NotifyRoleAsync(role, "Mở đợt thực tập", $"Đợt \"{p.Name}\" đã mở đăng ký.", "PeriodOpened", p.Id.ToString(), ct);
        notifier.Audit("OpenPeriod", "InternshipPeriod", p.Id);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>GĐ7: đóng đợt — mọi đăng ký phải có điểm đã công bố hoặc đã hủy/từ chối.</summary>
    public async Task CloseAsync(Guid id, CancellationToken ct)
    {
        var p = Guard.Found(await db.Periods.FindAsync([id], ct), "Đợt thực tập");
        if (p.Status != PeriodStatus.Open) throw new ConflictException("Chỉ đợt đang mở mới đóng được");
        var pending = await db.Internships.CountAsync(i => i.PeriodId == id &&
            (i.Status == InternshipStatus.Pending ||
             i.Status == InternshipStatus.NeedsRevision ||
             i.Status == InternshipStatus.Approved ||
             i.Status == InternshipStatus.Active ||
             i.Status == InternshipStatus.Grading ||
             ((i.Status == InternshipStatus.Passed || i.Status == InternshipStatus.Failed) && !i.IsScorePublished)), ct);
        if (pending > 0) throw new ConflictException($"Còn {pending} đăng ký chưa hoàn tất hoặc chưa công bố điểm, không thể đóng đợt");
        p.Status = PeriodStatus.Closed;
        p.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        notifier.Audit("ClosePeriod", "InternshipPeriod", p.Id);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>BR-01..03: kiểm tra điều kiện đăng ký của một sinh viên với một đợt.</summary>
    public async Task<EligibilityResult> CheckEligibilityAsync(Guid studentId, Guid periodId, CancellationToken ct)
    {
        var period = await GetVisiblePeriodAsync(periodId, ct);
        var s = Guard.Found(await db.Students.AsNoTracking().FirstOrDefaultAsync(x => x.UserId == studentId, ct), "Hồ sơ sinh viên");
        var cfg = period.GetConfig();
        var reasons = new List<string>();
        if (s.Credits < cfg.MinCredits) reasons.Add($"Thiếu {cfg.MinCredits - s.Credits} tín chỉ (yêu cầu {cfg.MinCredits}, hiện có {s.Credits})");
        if (cfg.RequirePassedTtcs && !s.HasPassedTtcs) reasons.Add("Chưa đạt Thực tập công sở");
        var dup = await db.Internships.AnyAsync(i => i.StudentId == studentId && i.PeriodId == periodId &&
            i.Status != InternshipStatus.Rejected && i.Status != InternshipStatus.Cancelled, ct);
        if (dup) reasons.Add("Đã có đăng ký hiệu lực trong đợt này");
        return new EligibilityResult(reasons.Count == 0, reasons);
    }

    private static void Apply(InternshipPeriod p, PeriodRequest r)
    {
        Guard.Require(!string.IsNullOrWhiteSpace(r.Name), "Tên đợt không được trống");
        Guard.Require(Enum.IsDefined(r.Type), "Loại đợt không hợp lệ");
        Guard.Require(r.RegisterStart < r.RegisterEnd, "Thời gian đăng ký không hợp lệ");
        Guard.Require(r.StartDate < r.EndDate, "Thời gian thực tập không hợp lệ");
        Guard.Require(r.RegisterEnd <= r.EndDate, "Hạn đăng ký phải trước khi kết thúc đợt");
        Guard.Require(r.ReportDeadline <= r.GradingDeadline, "Hạn chấm phải sau hạn nộp báo cáo");
        var cfg = r.Config ?? PeriodConfig.DefaultFor(r.Type);
        decimal[] weights = [cfg.CompanyWeight, cfg.ProcessWeight, cfg.ReportWeight, cfg.ReviewerWeight];
        Guard.Require(weights.All(weight => weight is >= 0 and <= 1) && weights.Sum() == 1m,
            "Mỗi tỷ lệ điểm phải từ 0% đến 100% và tổng phải bằng 100%");
        Guard.Require(cfg.MinCredits >= 0 && cfg.MinLogPercent is >= 0 and <= 100 && cfg.PassScore is >= 0 and <= 10,
            "Tín chỉ, tỷ lệ nhật ký hoặc điểm đạt không hợp lệ");
        Guard.Require(cfg.MinDurationWeeks > 0 && cfg.MaxDurationWeeks >= cfg.MinDurationWeeks &&
            cfg.MaxStudentsPerLecturer > 0 && cfg.MaxReviewStudents > 0 &&
            cfg.MaxApplicationsPerStudent > 0 && cfg.OfferExpiryDays > 0,
            "Thời lượng hoặc định mức của đợt không hợp lệ");
        p.Name = r.Name.Trim(); p.Type = r.Type;
        p.RegisterStart = Utc(r.RegisterStart); p.RegisterEnd = Utc(r.RegisterEnd);
        p.StartDate = Utc(r.StartDate); p.EndDate = Utc(r.EndDate);
        p.ReportDeadline = Utc(r.ReportDeadline); p.GradingDeadline = Utc(r.GradingDeadline);
        p.SetConfig(cfg);
    }
}
