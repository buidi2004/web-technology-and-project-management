using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Internship.Domain.Services;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.Services;

public sealed record NotificationDto(Guid Id, string Title, string Message, string Type, string? ReferenceId, bool IsRead, DateTime CreatedAt);
public sealed record AuditLogDto(Guid Id, string? ActorEmail, string Action, string EntityType, string EntityId, string? OldValuesJson, string? NewValuesJson, string? Reason, DateTime CreatedAt);
public sealed record FailedEmailDeliveryDto(Guid Id, Guid NotificationId, string Email, string Title, int AttemptCount, DateTime? LastAttemptAt);
public sealed record FormTemplateRequest(string Title, string Category, string? Description, Guid AttachmentId);
public sealed record BroadcastRequest(string Title, string Message, Guid? PeriodId = null);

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
        var canBulkUpdate = db is DbContext ef &&
            !string.Equals(ef.Database.ProviderName, "Microsoft.EntityFrameworkCore.InMemory", StringComparison.Ordinal);
        if (canBulkUpdate)
        {
            await q.ExecuteUpdateAsync(
                s => s.SetProperty(n => n.IsRead, true).SetProperty(n => n.ReadAt, now),
                ct);
        }
        else
        {
            var rows = await q.ToListAsync(ct);
            foreach (var row in rows) { row.IsRead = true; row.ReadAt = now; }
            if (rows.Count > 0) await db.SaveChangesAsync(ct);
        }
    }

    /// <summary>GV-10 / AD: gửi thông báo nhóm đến SV mình hướng dẫn (GVHD) hoặc toàn bộ SV đang thực tập theo đợt (Giáo vụ).</summary>
    public async Task<int> BroadcastToMyStudentsAsync(BroadcastRequest r, CancellationToken ct)
    {
        Guard.Require(!string.IsNullOrWhiteSpace(r.Title), "Phải nhập tiêu đề thông báo");
        Guard.Require(!string.IsNullOrWhiteSpace(r.Message), "Phải nhập nội dung thông báo");
        var uid = me.GetRequiredUserId();
        var title = r.Title.Trim();
        var message = r.Message.Trim();

        var q = db.Internships.AsNoTracking()
            .Where(i => i.Status == InternshipStatus.Active || i.Status == InternshipStatus.Approved || i.Status == InternshipStatus.Grading);

        string type;
        if (me.Role == Role.Lecturer)
        {
            q = q.Where(i => i.LecturerId == uid);
            type = "LecturerBroadcast";
        }
        else if (me.Role == Role.Admin)
        {
            if (r.PeriodId.HasValue) q = q.Where(i => i.PeriodId == r.PeriodId);
            type = "AdminBroadcast";
        }
        else
        {
            throw new ForbiddenException("Chỉ giảng viên hoặc Giáo vụ mới được gửi thông báo nhóm");
        }

        var ids = await q.Select(i => i.StudentId).Distinct().ToListAsync(ct);
        foreach (var id in ids) notifier.Notify(id, title, message, type);
        if (me.Role == Role.Admin)
            notifier.Audit("BroadcastNotification", "Notification", uid, newValues: new { count = ids.Count, title, r.PeriodId });
        await db.SaveChangesAsync(ct);
        return ids.Count;
    }
}

public sealed class AdminService(IAppDbContext db, ICurrentUserService me, FileService files, Notifier notifier)
{
    public async Task<IReadOnlyList<FailedEmailDeliveryDto>> FailedEmailDeliveriesAsync(int take, CancellationToken ct)
    {
        var retryBefore = DateTime.UtcNow.Subtract(NotificationEmailOutbox.RetryDelay);
        return await (from delivery in db.NotificationEmailOutboxes.AsNoTracking()
               join notification in db.Notifications.AsNoTracking() on delivery.NotificationId equals notification.Id
               join user in db.Users.AsNoTracking() on notification.UserId equals user.Id
               where delivery.SentAt == null
                   && delivery.AttemptCount >= NotificationEmailOutbox.MaxAttempts
                   && delivery.LastAttemptAt <= retryBefore
               orderby delivery.LastAttemptAt descending
               select new FailedEmailDeliveryDto(delivery.Id, notification.Id, user.Email, notification.Title,
                   delivery.AttemptCount, delivery.LastAttemptAt))
            .Take(Math.Clamp(take, 1, 200))
            .ToListAsync(ct);
    }

    public async Task RetryFailedEmailDeliveryAsync(Guid id, CancellationToken ct)
    {
        var delivery = Guard.Found(await db.NotificationEmailOutboxes.FirstOrDefaultAsync(x => x.Id == id, ct), "Email lỗi");
        if (delivery.SentAt is not null || delivery.AttemptCount < NotificationEmailOutbox.MaxAttempts
            || delivery.LastAttemptAt > DateTime.UtcNow.Subtract(NotificationEmailOutbox.RetryDelay))
            throw new ConflictException("Chỉ có thể gửi lại email đã hết số lần thử và không còn đang xử lý");
        delivery.AttemptCount = 0;
        delivery.LastAttemptAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
    }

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
    IReadOnlyList<CountBy> TopCompanies, IReadOnlyList<CountBy> ScoreDistribution, int PendingCompanies, int PendingJobPosts, int PendingInternships,
    int VerifiedCompanies = 0, int OpenJobPosts = 0, int PassedCount = 0, int FailedCount = 0, double PassRate = 0,
    int FinalizedCount = 0, int PublishedCount = 0, int MissingCompanyEvaluations = 0);

public sealed class DashboardService(IAppDbContext db, ICurrentUserService me, Notifier notifier, TrackingService tracking, TimeProvider? clock = null)
{
    /// <summary>AD-08: tỷ lệ có chỗ, phân bố DN, phổ điểm, tỷ lệ đạt & tiến độ chấm điểm theo đợt.</summary>
    public async Task<AdminStats> AdminAsync(Guid? periodId, CancellationToken ct)
    {
        var iq = db.Internships.AsNoTracking().AsQueryable();
        if (periodId.HasValue) iq = iq.Where(i => i.PeriodId == periodId);
        var students = await db.Students.CountAsync(ct);
        var valid = iq.Where(i => i.Status != InternshipStatus.Cancelled && i.Status != InternshipStatus.Rejected && i.Status != InternshipStatus.Draft);
        var registered = await valid.Select(i => i.StudentId).Distinct().CountAsync(ct);
        var placed = await valid.Where(i => i.CompanyName != "").Select(i => i.StudentId).Distinct().CountAsync(ct);

        var statusRows = await iq.GroupBy(i => i.Status).Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct);
        var statusMap = statusRows.ToDictionary(x => x.Key, x => x.N);
        var byStatus = statusRows.Select(x => new CountBy(x.Key.ToString(), x.N)).ToList();

        var top = (await valid.Where(i => i.CompanyName != "").GroupBy(i => i.CompanyName).Select(g => new { g.Key, N = g.Count() })
            .OrderByDescending(x => x.N).Take(10).ToListAsync(ct)).Select(x => new CountBy(x.Key, x.N)).ToList();

        // Gộp phổ điểm và các bộ đếm tiến độ chấm điểm vào 1 truy vấn SQL duy nhất.
        var agg = await iq.GroupBy(_ => 1).Select(g => new
        {
            Lt5 = g.Count(i => i.FinalScore != null && i.FinalScore < 5m),
            From5 = g.Count(i => i.FinalScore != null && i.FinalScore >= 5m && i.FinalScore < 7m),
            From7 = g.Count(i => i.FinalScore != null && i.FinalScore >= 7m && i.FinalScore < 8.5m),
            From85 = g.Count(i => i.FinalScore != null && i.FinalScore >= 8.5m),
            Finalized = g.Count(i => i.IsScoreLocked),
            Published = g.Count(i => i.IsScorePublished),
            MissingCompanyEvals = g.Count(i => i.Status == InternshipStatus.Grading && i.CompanyScore == null)
        }).FirstOrDefaultAsync(ct);
        var dist = new List<CountBy>
        {
            new("<5", agg?.Lt5 ?? 0),
            new("5-6.9", agg?.From5 ?? 0),
            new("7-8.4", agg?.From7 ?? 0),
            new("8.5-10", agg?.From85 ?? 0)
        };

        var passedCount = statusMap.GetValueOrDefault(InternshipStatus.Passed);
        var failedCount = statusMap.GetValueOrDefault(InternshipStatus.Failed);
        var pendingInternships = statusMap.GetValueOrDefault(InternshipStatus.Pending);
        var decidedCount = passedCount + failedCount;
        var passRate = decidedCount == 0 ? 0 : Math.Round(passedCount * 100.0 / decidedCount, 1);

        var companyStatusRows = await db.Companies.AsNoTracking()
            .GroupBy(c => c.VerifyStatus)
            .Select(g => new { g.Key, N = g.Count() })
            .ToListAsync(ct);
        var companyStatusMap = companyStatusRows.ToDictionary(x => x.Key, x => x.N);

        var jobQuery = db.JobPosts.AsNoTracking().AsQueryable();
        if (periodId.HasValue) jobQuery = jobQuery.Where(p => p.PeriodId == periodId);
        var jobStatusRows = await jobQuery
            .GroupBy(p => p.Status)
            .Select(g => new { g.Key, N = g.Count() })
            .ToListAsync(ct);
        var jobStatusMap = jobStatusRows.ToDictionary(x => x.Key, x => x.N);

        return new AdminStats(
            students,
            registered,
            placed,
            students == 0 ? 0 : Math.Round(placed * 100.0 / students, 1),
            byStatus,
            top,
            dist,
            companyStatusMap.GetValueOrDefault(CompanyVerifyStatus.Pending),
            jobStatusMap.GetValueOrDefault(JobPostStatus.PendingApproval),
            pendingInternships,
            companyStatusMap.GetValueOrDefault(CompanyVerifyStatus.Verified),
            jobStatusMap.GetValueOrDefault(JobPostStatus.Open),
            passedCount,
            failedCount,
            passRate,
            agg?.Finalized ?? 0,
            agg?.Published ?? 0,
            agg?.MissingCompanyEvals ?? 0);
    }

    public async Task<object> LecturerAsync(CancellationToken ct)
    {
        var uid = me.GetRequiredUserId();
        var assigned = await db.Internships.AsNoTracking()
            .Where(i => (i.LecturerId == uid || i.ReviewerId == uid)
                && (i.Status == InternshipStatus.Active || i.Status == InternshipStatus.Approved || i.Status == InternshipStatus.Grading))
            .Select(i => new { i.LecturerId, i.ReviewerId, i.Status, i.IsScoreLocked })
            .ToListAsync(ct);
        var students = assigned.Count(i => i.LecturerId == uid);
        var reviewStudents = assigned.Count(i => i.ReviewerId == uid);
        var toGrade = assigned.Count(i => i.LecturerId == uid && i.Status == InternshipStatus.Grading && !i.IsScoreLocked);
        var toReview = assigned.Count(i => i.ReviewerId == uid && i.Status == InternshipStatus.Grading && !i.IsScoreLocked);

        var pendingLogs = await db.WeeklyLogs.CountAsync(
            l => l.Internship.LecturerId == uid && l.LecturerReviewedAt == null
                && l.Internship.Status != InternshipStatus.Cancelled && l.Internship.Status != InternshipStatus.Rejected, ct);
        var pendingProposals = await db.Reports.CountAsync(
            r => r.Internship.LecturerId == uid && r.Type == ReportType.Proposal && r.Status == ReportStatus.Submitted
                && r.Internship.Status != InternshipStatus.Cancelled && r.Internship.Status != InternshipStatus.Rejected, ct);
        return new { students, reviewStudents, pendingLogs, pendingProposals, toGrade, toReview, lagging = await tracking.LaggingAsync(ct) };
    }

    public async Task<object> CompanyAsync(CancellationToken ct)
    {
        var cid = await notifier.CompanyIdOfAsync(me.GetRequiredUserId(), ct) ?? throw new ForbiddenException("Bạn không thuộc doanh nghiệp nào");
        var posts = await db.JobPosts.CountAsync(p => p.CompanyId == cid, ct);
        var now = (clock ?? TimeProvider.System).GetUtcNow().UtcDateTime;
        var openPosts = await db.JobPosts.CountAsync(p => p.CompanyId == cid && p.Status == JobPostStatus.Open
            && p.Deadline >= now && p.Period.Status == PeriodStatus.Open && p.Company.VerifyStatus == CompanyVerifyStatus.Verified, ct);
        var byStatus = await db.Applications.Where(a => a.JobPost.CompanyId == cid)
            .GroupBy(a => a.Status == ApplicationStatus.Offered && a.OfferExpiresAt < now ? ApplicationStatus.Expired : a.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Status, x => x.Count, ct);
        var apps = byStatus.Values.Sum();
        var accepted = byStatus.GetValueOrDefault(ApplicationStatus.Accepted);
        var pendingOffers = byStatus.GetValueOrDefault(ApplicationStatus.Offered);
        var interns = await db.Internships.CountAsync(i => i.CompanyId == cid && i.Status == InternshipStatus.Active, ct);
        return new { posts, openPosts, byStatus, pendingOffers, applications = apps, accepted, acceptRate = apps == 0 ? 0 : Math.Round(accepted * 100.0 / apps, 1), activeInterns = interns };
    }

    public async Task<object> StudentAsync(CancellationToken ct)
    {
        var uid = me.GetRequiredUserId();
        var appStatuses = await db.Applications.AsNoTracking()
            .Where(a => a.StudentId == uid && (a.Status == ApplicationStatus.Sent || a.Status == ApplicationStatus.UnderReview
                || a.Status == ApplicationStatus.Interview || a.Status == ApplicationStatus.Offered))
            .Select(a => a.Status)
            .ToListAsync(ct);
        var apps = appStatuses.Count(s => s != ApplicationStatus.Offered);
        var offers = appStatuses.Count(s => s == ApplicationStatus.Offered);
        var unreadNotifications = await db.Notifications.AsNoTracking().CountAsync(n => n.UserId == uid && !n.IsRead, ct);
        var currentRaw = await db.Internships.AsNoTracking().Where(i => i.StudentId == uid && i.Status != InternshipStatus.Cancelled && i.Status != InternshipStatus.Rejected)
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new { i.Id, i.Status, i.CompanyName, i.StartDate, i.EndDate, i.PeriodId, i.IsScorePublished, i.FinalScore })
            .FirstOrDefaultAsync(ct);
        int? missing = null;
        int reportsCount = 0;
        bool finalReportSubmitted = false;
        if (currentRaw is not null)
        {
            var reportTypes = await db.Reports.AsNoTracking()
                .Where(r => r.InternshipId == currentRaw.Id)
                .Select(r => r.Type)
                .ToListAsync(ct);
            reportsCount = reportTypes.Count;
            finalReportSubmitted = reportTypes.Contains(ReportType.FinalReport);
        }
        if (currentRaw is { Status: InternshipStatus.Active })
        {
            var i = await db.Internships.AsNoTracking()
                .Where(x => x.Id == currentRaw.Id)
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
        // BR-16: chỉ trả điểm tổng kết khi đã công bố.
        var current = currentRaw is null
            ? null
            : new
            {
                currentRaw.Id,
                currentRaw.Status,
                currentRaw.CompanyName,
                currentRaw.StartDate,
                currentRaw.EndDate,
                currentRaw.PeriodId,
                currentRaw.IsScorePublished,
                FinalScore = currentRaw.IsScorePublished ? currentRaw.FinalScore : null
            };
        return new { activeApplications = apps, pendingOffers = offers, current, missingLogs = missing, reportsCount, finalReportSubmitted, unreadNotifications };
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
