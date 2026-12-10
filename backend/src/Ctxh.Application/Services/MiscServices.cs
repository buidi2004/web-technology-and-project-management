using Ctxh.Application.Abstractions;
using Ctxh.Domain.Entities;
using Ctxh.Domain.Enums;
using Ctxh.Domain.Exceptions;
using Ctxh.Domain.Services;
using Microsoft.EntityFrameworkCore;

namespace Ctxh.Application.Services;

public sealed record NotificationDto(Guid Id, string Title, string Message, string Type, string? ReferenceId, bool IsRead, DateTime CreatedAt);
public sealed record AuditLogDto(Guid Id, string? ActorEmail, string Action, string EntityType, string EntityId, string? OldValuesJson, string? NewValuesJson, string? Reason, DateTime CreatedAt);
public sealed record FormTemplateRequest(string Title, string Category, string? Description, Guid AttachmentId);
public sealed record BroadcastRequest(string Title, string Message);

public sealed class NotificationService(IAppDbContext db, ICurrentUserService me, Notifier notifier)
{
    public async Task<(IReadOnlyList<NotificationDto> Items, int Unread)> ListAsync(bool unreadOnly, int take, CancellationToken ct)
    {
        var uid = me.GetRequiredUserId();
        var q = db.Notifications.AsNoTracking().Where(n => n.UserId == uid);
        var unread = await q.CountAsync(n => !n.IsRead, ct);
        if (unreadOnly) q = q.Where(n => !n.IsRead);
        var items = await q.OrderByDescending(n => n.CreatedAt).Take(Math.Clamp(take, 1, 200))
            .Select(n => new NotificationDto(n.Id, n.Title, n.Message, n.Type, n.ReferenceId, n.IsRead, n.CreatedAt)).ToListAsync(ct);
        return (items, unread);
    }

    public async Task MarkReadAsync(Guid? id, CancellationToken ct)
    {
        var uid = me.GetRequiredUserId();
        var q = db.Notifications.Where(n => n.UserId == uid && !n.IsRead);
        if (id.HasValue) q = q.Where(n => n.Id == id);
        foreach (var n in await q.ToListAsync(ct)) { n.IsRead = true; n.ReadAt = DateTime.UtcNow; }
        await db.SaveChangesAsync(ct);
    }

    /// <summary>GV-10: gửi thông báo nhóm đến SV mình hướng dẫn.</summary>
    public async Task<int> BroadcastToMyStudentsAsync(BroadcastRequest r, CancellationToken ct)
    {
        var uid = me.GetRequiredUserId();
        var ids = await db.Internships.Where(i => i.LecturerId == uid && (i.Status == InternshipStatus.Active || i.Status == InternshipStatus.Approved || i.Status == InternshipStatus.Grading))
            .Select(i => i.StudentId).Distinct().ToListAsync(ct);
        foreach (var id in ids) notifier.Notify(id, r.Title, r.Message, "LecturerBroadcast");
        await db.SaveChangesAsync(ct);
        return ids.Count;
    }
}

public sealed class AdminService(IAppDbContext db, ICurrentUserService me, FileService files)
{
    public Task<PagedResult<AuditLogDto>> AuditAsync(string? entityType, string? entityId, int page, int pageSize, CancellationToken ct)
    {
        var q = db.AuditLogs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(entityType)) q = q.Where(a => a.EntityType == entityType);
        if (!string.IsNullOrWhiteSpace(entityId)) q = q.Where(a => a.EntityId == entityId);
        return q.OrderByDescending(a => a.CreatedAt).Select(a => new AuditLogDto(a.Id, a.ActorEmail, a.Action, a.EntityType, a.EntityId,
            a.OldValuesJson, a.NewValuesJson, a.Reason, a.CreatedAt)).ToPagedAsync(page, pageSize, ct);
    }

    public async Task<IReadOnlyList<FormTemplate>> FormsAsync(CancellationToken ct) =>
        await db.FormTemplates.AsNoTracking().OrderBy(f => f.Category).ThenBy(f => f.Title).ToListAsync(ct);

    public async Task<FormTemplate> AddFormAsync(FormTemplateRequest r, CancellationToken ct)
    {
        await files.GetAsync(r.AttachmentId, "form", ct);
        var f = new FormTemplate { Title = r.Title, Category = r.Category, Description = r.Description, FileUrl = $"/api/files/{r.AttachmentId}", UploadedByUserId = me.GetRequiredUserId() };
        db.FormTemplates.Add(f);
        await db.SaveChangesAsync(ct);
        return f;
    }
}

public sealed record CountBy(string Key, int Count);
public sealed record AdminStats(int Students, int Registered, int Placed, double PlacedRate, IReadOnlyList<CountBy> ByStatus,
    IReadOnlyList<CountBy> TopCompanies, IReadOnlyList<CountBy> ScoreDistribution, int PendingCompanies, int PendingJobPosts, int PendingInternships);

public sealed class DashboardService(IAppDbContext db, ICurrentUserService me, Notifier notifier, TrackingService tracking)
{
    /// <summary>AD-08: tỷ lệ có chỗ, phân bố DN, phổ điểm.</summary>
    public async Task<AdminStats> AdminAsync(Guid? periodId, CancellationToken ct)
    {
        var iq = db.Internships.AsNoTracking().AsQueryable();
        if (periodId.HasValue) iq = iq.Where(i => i.PeriodId == periodId);
        var students = await db.Students.CountAsync(ct);
        var valid = iq.Where(i => i.Status != InternshipStatus.Cancelled && i.Status != InternshipStatus.Rejected && i.Status != InternshipStatus.Draft);
        var registered = await valid.Select(i => i.StudentId).Distinct().CountAsync(ct);
        var placed = await valid.Where(i => i.CompanyName != "").Select(i => i.StudentId).Distinct().CountAsync(ct);
        var byStatus = (await iq.GroupBy(i => i.Status).Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct)).Select(x => new CountBy(x.Key.ToString(), x.N)).ToList();
        var top = (await valid.Where(i => i.CompanyName != "").GroupBy(i => i.CompanyName).Select(g => new { g.Key, N = g.Count() })
            .OrderByDescending(x => x.N).Take(10).ToListAsync(ct)).Select(x => new CountBy(x.Key, x.N)).ToList();
        var scores = await iq.Where(i => i.FinalScore != null).Select(i => i.FinalScore!.Value).ToListAsync(ct);
        var dist = new[] { ("<5", 0m, 5m), ("5-6.9", 5m, 7m), ("7-8.4", 7m, 8.5m), ("8.5-10", 8.5m, 10.01m) }
            .Select(b => new CountBy(b.Item1, scores.Count(s => s >= b.Item2 && s < b.Item3))).ToList();
        return new AdminStats(students, registered, placed, registered == 0 ? 0 : Math.Round(placed * 100.0 / students, 1), byStatus, top, dist,
            await db.Companies.CountAsync(c => c.VerifyStatus == CompanyVerifyStatus.Pending, ct),
            await db.JobPosts.CountAsync(p => p.Status == JobPostStatus.PendingApproval, ct),
            await db.Internships.CountAsync(i => i.Status == InternshipStatus.Pending, ct));
    }

    public async Task<object> LecturerAsync(CancellationToken ct)
    {
        var uid = me.GetRequiredUserId();
        var students = await db.Internships.CountAsync(i => i.LecturerId == uid && (i.Status == InternshipStatus.Active || i.Status == InternshipStatus.Approved || i.Status == InternshipStatus.Grading), ct);
        var pendingLogs = await db.WeeklyLogs.CountAsync(l => l.Internship.LecturerId == uid && l.LecturerReviewedAt == null, ct);
        var pendingProposals = await db.Reports.CountAsync(r => r.Internship.LecturerId == uid && r.Type == ReportType.Proposal && r.Status == ReportStatus.Submitted, ct);
        var toGrade = await db.Internships.CountAsync(i => i.LecturerId == uid && i.Status == InternshipStatus.Grading && !i.IsScoreLocked, ct);
        return new { students, pendingLogs, pendingProposals, toGrade, lagging = await tracking.LaggingAsync(ct) };
    }

    public async Task<object> CompanyAsync(CancellationToken ct)
    {
        var cid = await notifier.CompanyIdOfAsync(me.GetRequiredUserId(), ct) ?? throw new ForbiddenException("Bạn không thuộc doanh nghiệp nào");
        var posts = await db.JobPosts.CountAsync(p => p.CompanyId == cid, ct);
        var openPosts = await db.JobPosts.CountAsync(p => p.CompanyId == cid && p.Status == JobPostStatus.Open, ct);
        var apps = await db.Applications.CountAsync(a => a.JobPost.CompanyId == cid, ct);
        var accepted = await db.Applications.CountAsync(a => a.JobPost.CompanyId == cid && a.Status == ApplicationStatus.Accepted, ct);
        var interns = await db.Internships.CountAsync(i => i.CompanyId == cid && i.Status == InternshipStatus.Active, ct);
        return new { posts, openPosts, applications = apps, accepted, acceptRate = apps == 0 ? 0 : Math.Round(accepted * 100.0 / apps, 1), activeInterns = interns };
    }

    public async Task<object> StudentAsync(CancellationToken ct)
    {
        var uid = me.GetRequiredUserId();
        var apps = await db.Applications.CountAsync(a => a.StudentId == uid && (a.Status == ApplicationStatus.Sent || a.Status == ApplicationStatus.UnderReview || a.Status == ApplicationStatus.Interview), ct);
        var offers = await db.Applications.CountAsync(a => a.StudentId == uid && a.Status == ApplicationStatus.Offered, ct);
        var current = await db.Internships.AsNoTracking().Where(i => i.StudentId == uid && i.Status != InternshipStatus.Cancelled && i.Status != InternshipStatus.Rejected)
            .OrderByDescending(i => i.CreatedAt).Select(i => new { i.Id, i.Status, i.CompanyName, i.StartDate, i.EndDate, i.PeriodId }).FirstOrDefaultAsync(ct);
        int? missing = null;
        if (current is { Status: InternshipStatus.Active })
        {
            var i = await db.Internships.Include(x => x.WeeklyLogs).FirstAsync(x => x.Id == current.Id, ct);
            var now = DateTime.UtcNow;
            missing = Enumerable.Range(1, i.TotalWeeks).Count(w => ScoringCalculator.GetWeeklyLogDeadlineUtc(i.StartDate, w) < now) -
                i.WeeklyLogs.Select(l => l.WeekNo).Distinct().Count(w => ScoringCalculator.GetWeeklyLogDeadlineUtc(i.StartDate, w) < now);
        }
        return new { activeApplications = apps, pendingOffers = offers, current, missingLogs = missing };
    }
}

/// <summary>Tác vụ định kỳ: hết hạn đề nghị/tin, chuyển trạng thái, nhắc hạn nhật ký.</summary>
public sealed class MaintenanceService(IAppDbContext db, ApplicationService apps, JobPostService jobs, InternshipService internships, Notifier notifier, TimeProvider clock)
{
    public async Task RunAsync(CancellationToken ct)
    {
        await apps.ExpireOffersAsync(ct);
        await jobs.ExpireAsync(ct);
        await internships.RefreshStatusesAsync(ct);
        await RemindLogsAsync(ct);
        await LockReportsAsync(ct);
    }

    private async Task RemindLogsAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var active = await db.Internships.Include(i => i.WeeklyLogs).Where(i => i.Status == InternshipStatus.Active).ToListAsync(ct);
        foreach (var i in active)
            for (var w = 1; w <= i.TotalWeeks; w++)
            {
                var deadline = ScoringCalculator.GetWeeklyLogDeadlineUtc(i.StartDate, w);
                if (deadline < now || deadline > now.AddHours(24) || i.WeeklyLogs.Any(l => l.WeekNo == w)) continue;
                var key = $"{i.Id}:{w}";
                if (await db.Notifications.AnyAsync(n => n.Type == "LogReminder" && n.ReferenceId == key, ct)) continue;
                notifier.Notify(i.StudentId, "Sắp đến hạn nộp nhật ký", $"Nhật ký tuần {w} hết hạn sau chưa đầy 24 giờ.", "LogReminder", key);
            }
        await db.SaveChangesAsync(ct);
    }

    private async Task LockReportsAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var reps = await db.Reports.Where(r => !r.IsLocked && r.Type == ReportType.FinalReport && r.Internship.Period.ReportDeadline < now).ToListAsync(ct);
        foreach (var r in reps) { r.IsLocked = true; r.Status = ReportStatus.Locked; }
        if (reps.Count > 0) await db.SaveChangesAsync(ct);
    }
}
