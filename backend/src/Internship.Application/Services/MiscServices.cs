using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Internship.Domain.Services;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.Services;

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
        var now = DateTime.UtcNow;
        await q.ExecuteUpdateAsync(
            s => s.SetProperty(n => n.IsRead, true).SetProperty(n => n.ReadAt, now),
            ct);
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

public sealed class AdminService(IAppDbContext db, ICurrentUserService me, FileService files, Notifier notifier)
{
    public Task<PagedResult<AuditLogDto>> AuditAsync(string? action, string? entityType, string? entityId, int page, int pageSize, CancellationToken ct)
    {
        var q = db.AuditLogs.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(action))
        {
            var act = action.Trim().ToLower();
            q = q.Where(a => a.Action.ToLower().Contains(act));
        }
        if (!string.IsNullOrWhiteSpace(entityType))
        {
            var et = entityType.Trim().ToLower();
            q = q.Where(a => a.EntityType.ToLower() == et);
        }
        if (!string.IsNullOrWhiteSpace(entityId))
        {
            var eid = entityId.Trim();
            q = q.Where(a => a.EntityId == eid);
        }
        return q.OrderByDescending(a => a.CreatedAt).Select(a => new AuditLogDto(a.Id, a.ActorEmail, a.Action, a.EntityType, a.EntityId,
            a.OldValuesJson, a.NewValuesJson, a.Reason, a.CreatedAt)).ToPagedAsync(page, pageSize, ct);
    }

    public async Task<IReadOnlyList<FormTemplate>> FormsAsync(CancellationToken ct) =>
        await db.FormTemplates.AsNoTracking().OrderBy(f => f.Category).ThenBy(f => f.Title).ToListAsync(ct);

    public async Task<FormTemplate> AddFormAsync(FormTemplateRequest r, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(r.Title))
            throw new BadRequestException("Tiêu đề biểu mẫu không được để trống");
        var category = string.IsNullOrWhiteSpace(r.Category) ? "Chung" : r.Category.Trim();
        await files.GetAsync(r.AttachmentId, "form", ct);
        var f = new FormTemplate
        {
            Title = r.Title.Trim(),
            Category = category,
            Description = string.IsNullOrWhiteSpace(r.Description) ? null : r.Description.Trim(),
            FileUrl = $"/api/files/{r.AttachmentId}",
            UploadedByUserId = me.GetRequiredUserId(),
        };
        db.FormTemplates.Add(f);
        notifier.Audit("AddFormTemplate", "FormTemplate", f.Id, newValues: new { f.Title, f.Category, f.FileUrl });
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
        var scoreBuckets = await iq.Where(i => i.FinalScore != null).GroupBy(_ => 1).Select(g => new
        {
            Lt5 = g.Count(i => i.FinalScore < 5m),
            From5 = g.Count(i => i.FinalScore >= 5m && i.FinalScore < 7m),
            From7 = g.Count(i => i.FinalScore >= 7m && i.FinalScore < 8.5m),
            From85 = g.Count(i => i.FinalScore >= 8.5m)
        }).FirstOrDefaultAsync(ct);
        var dist = new List<CountBy>
        {
            new("<5", scoreBuckets?.Lt5 ?? 0),
            new("5-6.9", scoreBuckets?.From5 ?? 0),
            new("7-8.4", scoreBuckets?.From7 ?? 0),
            new("8.5-10", scoreBuckets?.From85 ?? 0)
        };
        return new AdminStats(students, registered, placed, registered == 0 ? 0 : Math.Round(placed * 100.0 / students, 1), byStatus, top, dist,
            await db.Companies.CountAsync(c => c.VerifyStatus == CompanyVerifyStatus.Pending, ct),
            await db.JobPosts.CountAsync(p => p.Status == JobPostStatus.PendingApproval, ct),
            await db.Internships.CountAsync(i => i.Status == InternshipStatus.Pending, ct));
    }

    public async Task<object> LecturerAsync(CancellationToken ct)
    {
        var uid = me.GetRequiredUserId();
        var students = await db.Internships.CountAsync(i => i.LecturerId == uid && (i.Status == InternshipStatus.Active || i.Status == InternshipStatus.Approved || i.Status == InternshipStatus.Grading), ct);
        var pendingLogs = await db.WeeklyLogs.CountAsync(
            l => l.Internship.LecturerId == uid && l.LecturerReviewedAt == null
                && l.Internship.Status != InternshipStatus.Cancelled && l.Internship.Status != InternshipStatus.Rejected, ct);
        var pendingProposals = await db.Reports.CountAsync(
            r => r.Internship.LecturerId == uid && r.Type == ReportType.Proposal && r.Status == ReportStatus.Submitted
                && r.Internship.Status != InternshipStatus.Cancelled && r.Internship.Status != InternshipStatus.Rejected, ct);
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
            var i = await db.Internships.AsNoTracking()
                .Where(x => x.Id == current.Id)
                .Select(x => new
                {
                    x.StartDate,
                    x.EndDate,
                    Weeks = x.WeeklyLogs.Select(l => l.WeekNo).ToList()
                })
                .FirstAsync(ct);
            var now = DateTime.UtcNow;
            var totalWeeks = Math.Max(1, (int)Math.Ceiling((i.EndDate.Date - i.StartDate.Date).TotalDays / 7.0));
            missing = Enumerable.Range(1, totalWeeks).Count(w => ScoringCalculator.GetWeeklyLogDeadlineUtc(i.StartDate, w) < now) -
                i.Weeks.Distinct().Count(w => ScoringCalculator.GetWeeklyLogDeadlineUtc(i.StartDate, w) < now);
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
        var active = await db.Internships.AsNoTracking()
            .Where(i => i.Status == InternshipStatus.Active)
            .Select(i => new
            {
                i.Id,
                i.StudentId,
                i.StartDate,
                i.EndDate,
                SubmittedWeeks = i.WeeklyLogs.Select(l => l.WeekNo).ToList()
            })
            .ToListAsync(ct);

        var due = new List<(Guid StudentId, int WeekNo, string Key)>();
        foreach (var i in active)
        {
            var totalWeeks = Math.Max(1, (int)Math.Ceiling((i.EndDate.Date - i.StartDate.Date).TotalDays / 7.0));
            for (var w = 1; w <= totalWeeks; w++)
            {
                var deadline = ScoringCalculator.GetWeeklyLogDeadlineUtc(i.StartDate, w);
                if (deadline < now || deadline > now.AddHours(24) || i.SubmittedWeeks.Contains(w)) continue;
                due.Add((i.StudentId, w, $"{i.Id}:{w}"));
            }
        }
        if (due.Count == 0) return;

        // Một truy vấn kiểm tra nhắc hạn đã gửi thay vì một truy vấn cho mỗi tuần còn thiếu.
        var keys = due.Select(d => d.Key).Distinct().ToList();
        var reminded = (await db.Notifications.AsNoTracking()
                .Where(n => n.Type == "LogReminder" && n.ReferenceId != null && keys.Contains(n.ReferenceId))
                .Select(n => n.ReferenceId!)
                .ToListAsync(ct))
            .ToHashSet(StringComparer.Ordinal);

        foreach (var d in due)
        {
            if (!reminded.Add(d.Key)) continue;
            notifier.Notify(d.StudentId, "Sắp đến hạn nộp nhật ký", $"Nhật ký tuần {d.WeekNo} hết hạn sau chưa đầy 24 giờ.", "LogReminder", d.Key);
        }
        await db.SaveChangesAsync(ct);
    }

    private async Task LockReportsAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var pastDeadlinePeriods = await db.Periods.AsNoTracking()
            .Where(p => p.ReportDeadline < now)
            .Select(p => p.Id)
            .ToListAsync(ct);
        if (pastDeadlinePeriods.Count == 0) return;

        await db.Reports
            .Where(r => !r.IsLocked && r.Type == ReportType.FinalReport && pastDeadlinePeriods.Contains(r.Internship.PeriodId))
            .ExecuteUpdateAsync(
                s => s.SetProperty(r => r.IsLocked, true).SetProperty(r => r.Status, ReportStatus.Locked),
                ct);
    }
}
