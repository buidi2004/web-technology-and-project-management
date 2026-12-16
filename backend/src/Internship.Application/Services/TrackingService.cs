using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Internship.Domain.Services;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.Services;

public sealed record WeeklyLogRequest(int WeekNo, string TasksDone, string Results, string? Difficulties, string? NextWeekPlan, Guid? AttachmentId);
public sealed record WeeklyLogDto(Guid Id, Guid InternshipId, int WeekNo, string TasksDone, string Results, string? Difficulties,
    string? NextWeekPlan, string? AttachmentUrl, DateTime SubmittedAt, bool IsLate, WeeklyLogStatus Status, bool MentorConfirmed,
    string? MentorNote, string? LecturerComment, DateTime Deadline);
public sealed record LogReviewRequest(bool Approve, string? Comment);
public sealed record MentorConfirmRequest(bool Confirmed, string? Note);
public sealed record ReportRequest(Guid InternshipId, ReportType Type, Guid AttachmentId);
public sealed record ReportDto(Guid Id, Guid InternshipId, ReportType Type, string FileName, string FileUrl, long FileSizeBytes,
    string FileSha256, int Version, ReportStatus Status, string? Feedback, bool IsLocked, DateTime CreatedAt);
public sealed record ReportReviewRequest(bool Approve, string? Feedback);
public sealed record MeetingRequest(Guid InternshipId, DateTime ScheduledAt, string LocationOrLink, string Agenda, string? Minutes);
public sealed record UpdateMeetingRequest(DateTime? ScheduledAt, string? LocationOrLink, string? Agenda, string? Minutes);
public sealed record MeetingDto(Guid Id, Guid InternshipId, Guid LecturerId, DateTime ScheduledAt, string LocationOrLink, string Agenda, string? Minutes, DateTime CreatedAt, DateTime? UpdatedAt);
public sealed record FeedbackRequest(int Rating, string? Comment);

/// <summary>Nhật ký tuần, báo cáo, đề cương, lịch hẹn, phản hồi DN.</summary>
public sealed class TrackingService(IAppDbContext db, ICurrentUserService me, Notifier notifier, InternshipService internships,
    FileService files, TimeProvider clock)
{
    private static WeeklyLogDto ToDto(WeeklyLog l, DateTime start) => new(l.Id, l.InternshipId, l.WeekNo, l.TasksDone, l.Results, l.Difficulties,
        l.NextWeekPlan, l.AttachmentUrl, l.SubmittedAt, l.IsLate, l.Status, l.MentorConfirmed, l.MentorNote, l.LecturerComment,
        ScoringCalculator.GetWeeklyLogDeadlineUtc(start, l.WeekNo));

    private static ReportDto ToDto(ReportSubmission r) => new(r.Id, r.InternshipId, r.Type, r.FileName, r.FileUrl, r.FileSizeBytes,
        r.FileSha256, r.Version, r.Status, r.Feedback, r.IsLocked, r.CreatedAt);

    private static MeetingDto ToDto(Meeting m) => new(m.Id, m.InternshipId, m.LecturerId, m.ScheduledAt,
        m.LocationOrLink, m.Agenda, m.Minutes, m.CreatedAt, m.UpdatedAt);

    // ---- Nhật ký tuần (UC-SV-03) ----
    public async Task<WeeklyLogDto> SubmitLogAsync(Guid internshipId, WeeklyLogRequest r, CancellationToken ct)
    {
        await internships.RefreshStatusesAsync(ct);
        var i = await internships.LoadForUserAsync(internshipId, ct);
        if (me.Role != Role.Student) throw new ForbiddenException("Chỉ sinh viên mới nộp nhật ký");
        if (i.Status != InternshipStatus.Active) throw new ConflictException("Chỉ đăng ký đang thực tập mới nộp được nhật ký");
        Guard.Require(r.WeekNo >= 1 && r.WeekNo <= i.TotalWeeks, $"Tuần phải từ 1 đến {i.TotalWeeks}");
        Guard.Require(!string.IsNullOrWhiteSpace(r.TasksDone) && !string.IsNullOrWhiteSpace(r.Results), "Cần nhập công việc đã làm và kết quả");
        var now = clock.GetUtcNow().UtcDateTime;
        var weekStart = i.StartDate.Date.AddDays((r.WeekNo - 1) * 7);
        Guard.Require(weekStart <= now, "Chưa đến tuần này");

        string? url = null;
        if (r.AttachmentId is { } aid)
        {
            var att = await files.GetAsync(aid, "log", ct);
            if (att.UploadedByUserId != me.UserId) throw new ForbiddenException("Tệp không thuộc về bạn");
            url = $"/api/files/{aid}";
        }

        var log = await db.WeeklyLogs.FirstOrDefaultAsync(l => l.InternshipId == i.Id && l.WeekNo == r.WeekNo, ct);
        if (log is not null && log.Status == WeeklyLogStatus.Approved) throw new ConflictException("Nhật ký đã được GV xác nhận Đạt, không sửa được");
        log ??= db.WeeklyLogs.Add(new WeeklyLog { InternshipId = i.Id, WeekNo = r.WeekNo }).Entity;
        var deadline = ScoringCalculator.GetWeeklyLogDeadlineUtc(i.StartDate, r.WeekNo);
        log.TasksDone = r.TasksDone.Trim(); log.Results = r.Results.Trim();
        log.Difficulties = string.IsNullOrWhiteSpace(r.Difficulties) ? null : r.Difficulties.Trim();
        log.NextWeekPlan = string.IsNullOrWhiteSpace(r.NextWeekPlan) ? null : r.NextWeekPlan.Trim();
        log.AttachmentUrl = url ?? log.AttachmentUrl; log.SubmittedAt = now; log.IsLate = now > deadline;
        log.Status = log.IsLate ? WeeklyLogStatus.Late : WeeklyLogStatus.Submitted;
        // A resubmission must return to the lecturer queue with old feedback cleared.
        log.LecturerReviewedAt = null; log.LecturerComment = null;
        log.UpdatedAt = now;
        if (i.LecturerId is { } lid) notifier.Notify(lid, "Nhật ký mới", $"{i.Student.User.FullName} nộp nhật ký tuần {r.WeekNo}", "LogSubmitted", log.Id.ToString(), NotificationChannel.Web);
        await db.SaveChangesAsync(ct);
        return ToDto(log, i.StartDate);
    }

    public async Task<IReadOnlyList<WeeklyLogDto>> ListLogsAsync(Guid internshipId, CancellationToken ct)
    {
        var i = await internships.AuthorizeReadAsync(internshipId, ct);
        var logs = await db.WeeklyLogs.AsNoTracking().Where(l => l.InternshipId == i.Id).OrderBy(l => l.WeekNo).ToListAsync(ct);
        return logs.Select(l => ToDto(l, i.StartDate)).ToList();
    }

    /// <summary>GV-05: nhật ký chờ xem của các SV mình hướng dẫn.</summary>
    public async Task<IReadOnlyList<WeeklyLogDto>> PendingLogsForLecturerAsync(CancellationToken ct)
    {
        var uid = me.GetRequiredUserId();
        var rows = await db.WeeklyLogs.AsNoTracking()
            .Where(l => l.Internship.LecturerId == uid && l.LecturerReviewedAt == null
                && l.Internship.Status != InternshipStatus.Cancelled && l.Internship.Status != InternshipStatus.Rejected)
            .OrderBy(l => l.SubmittedAt)
            .Select(l => new { Log = l, l.Internship.StartDate })
            .ToListAsync(ct);
        return rows.Select(x => ToDto(x.Log, x.StartDate)).ToList();
    }

    public async Task<WeeklyLogDto> ReviewLogAsync(Guid logId, LogReviewRequest r, CancellationToken ct)
    {
        var log = Guard.Found(await db.WeeklyLogs.Include(l => l.Internship).FirstOrDefaultAsync(l => l.Id == logId, ct), "Nhật ký");
        if (log.Internship.Status is InternshipStatus.Cancelled or InternshipStatus.Rejected)
            throw new ConflictException("Hồ sơ thực tập đã bị hủy hoặc từ chối");
        if (log.Internship.LecturerId != me.UserId) throw new ForbiddenException("Chỉ GVHD mới nhận xét nhật ký");
        if (log.Status == WeeklyLogStatus.Approved) throw new ConflictException("Nhật ký đã được duyệt, không thể duyệt lại");
        if (!r.Approve) Guard.Require(!string.IsNullOrWhiteSpace(r.Comment), "Cần nhập góp ý khi yêu cầu bổ sung");
        var now = clock.GetUtcNow().UtcDateTime;
        log.Status = r.Approve ? WeeklyLogStatus.Approved : WeeklyLogStatus.NeedsRevision;
        log.LecturerComment = r.Comment; log.LecturerReviewedAt = now; log.UpdatedAt = now;
        notifier.Notify(log.Internship.StudentId, "GV nhận xét nhật ký", $"Tuần {log.WeekNo}: {(r.Approve ? "Đạt" : "Cần bổ sung")}", "LogReviewed", log.Id.ToString());
        await db.SaveChangesAsync(ct);
        return ToDto(log, log.Internship.StartDate);
    }

    /// <summary>NTD-09: mentor xác nhận.</summary>
    public async Task MentorConfirmAsync(Guid logId, MentorConfirmRequest r, CancellationToken ct)
    {
        var log = Guard.Found(await db.WeeklyLogs.Include(l => l.Internship).FirstOrDefaultAsync(l => l.Id == logId, ct), "Nhật ký");
        if (log.Internship.Status is InternshipStatus.Cancelled or InternshipStatus.Rejected)
            throw new ConflictException("Hồ sơ thực tập đã bị hủy hoặc từ chối");
        if (!r.Confirmed && log.Status == WeeklyLogStatus.Approved)
            throw new ConflictException("Nhật ký đã được GVHD duyệt Đạt, không thể hủy xác nhận");
        var cid = await notifier.CompanyIdOfAsync(me.GetRequiredUserId(), ct);
        if (cid is null || log.Internship.CompanyId != cid) throw new ForbiddenException("Không thuộc doanh nghiệp tiếp nhận");
        var now = clock.GetUtcNow().UtcDateTime;
        log.MentorConfirmed = r.Confirmed; log.MentorNote = r.Note; log.MentorConfirmedAt = now; log.UpdatedAt = now;
        await db.SaveChangesAsync(ct);
    }

    /// <summary>GV-06 / US-GV-01: SV thiếu từ 2 nhật ký (tính theo các tuần đã quá hạn).</summary>
    public async Task<IReadOnlyList<LaggingStudent>> LaggingAsync(CancellationToken ct)
    {
        await internships.RefreshStatusesAsync(ct);
        var uid = me.GetRequiredUserId();
        var now = clock.GetUtcNow().UtcDateTime;
        var q = db.Internships.AsNoTracking().Where(i => i.Status == InternshipStatus.Active);
        if (me.Role == Role.Lecturer) q = q.Where(i => i.LecturerId == uid);
        var list = await q.Select(i => new
        {
            i.Id,
            StudentName = i.Student.User.FullName,
            StudentCode = i.Student.StudentCode,
            i.StartDate,
            i.EndDate,
            Weeks = i.WeeklyLogs.Select(l => l.WeekNo).ToList()
        }).ToListAsync(ct);
        var res = new List<LaggingStudent>();
        foreach (var i in list)
        {
            var totalWeeks = Math.Max(1, (int)Math.Ceiling((i.EndDate.Date - i.StartDate.Date).TotalDays / 7.0));
            int due = Enumerable.Range(1, totalWeeks).Count(w => ScoringCalculator.GetWeeklyLogDeadlineUtc(i.StartDate, w) < now);
            int submitted = i.Weeks.Distinct().Count(w => ScoringCalculator.GetWeeklyLogDeadlineUtc(i.StartDate, w) < now);
            if (due - submitted >= 2) res.Add(new LaggingStudent(i.Id, i.StudentName, i.StudentCode, due - submitted));
        }
        return res;
    }

    // ---- Đề cương / báo cáo cuối (UC-SV-04, UC-GV-01) ----
    public async Task<ReportDto> SubmitReportAsync(ReportRequest r, CancellationToken ct)
    {
        await internships.RefreshStatusesAsync(ct);
        var i = await internships.LoadForUserAsync(r.InternshipId, ct);
        if (me.Role != Role.Student) throw new ForbiddenException("Chỉ sinh viên mới nộp");
        var cfg = i.Period.GetConfig();
        var now = clock.GetUtcNow().UtcDateTime;
        var a = await files.GetAsync(r.AttachmentId, r.Type == ReportType.Proposal ? "proposal" : "report", ct);
        if (a.UploadedByUserId != me.UserId) throw new ForbiddenException("Tệp không thuộc về bạn");
        if (i.Status is not (InternshipStatus.Active or InternshipStatus.Grading or InternshipStatus.Approved)) throw new ConflictException("Đăng ký chưa ở trạng thái nộp được");
        if (r.Type == ReportType.Proposal && (i.Status == InternshipStatus.Grading || now > i.Period.ReportDeadline))
            throw new ConflictException("Đã quá hạn nộp tài liệu, không thể nộp đề cương mới");

        if (r.Type == ReportType.FinalReport)
        {
            if (i.Status == InternshipStatus.Approved) throw new ConflictException("Chưa bắt đầu thực tập");
            if (now > i.Period.ReportDeadline) throw new ConflictException("Đã quá hạn nộp báo cáo, phiên bản cuối đã bị khóa");
            var submitted = await db.WeeklyLogs.Where(l => l.InternshipId == i.Id).Select(l => l.WeekNo).Distinct().CountAsync(ct);
            if (!ScoringCalculator.MeetsMinimumLogPercentage(submitted, i.TotalWeeks, cfg.MinLogPercent))
                throw new ConflictException($"Cần nộp ít nhất {cfg.MinLogPercent}% nhật ký ({submitted}/{i.TotalWeeks}) trước khi nộp báo cáo (BR-12)");
            if (cfg.RequireProposal && !await db.Reports.AnyAsync(x => x.InternshipId == i.Id && x.Type == ReportType.Proposal && (x.Status == ReportStatus.Approved || x.Status == ReportStatus.Locked), ct))
                throw new ConflictException("Đề cương chưa được GVHD duyệt");
        }
        var latest = await db.Reports.Where(x => x.InternshipId == i.Id && x.Type == r.Type).OrderByDescending(x => x.Version).FirstOrDefaultAsync(ct);
        if (latest is { IsLocked: true } or { Status: ReportStatus.Locked } || latest is { Status: ReportStatus.Approved, Type: ReportType.Proposal })
            throw new ConflictException(r.Type == ReportType.Proposal ? "Đề cương đã duyệt hoặc bị khóa" : "Báo cáo cuối đã bị khóa, không thể nộp mới");
        var rep = new ReportSubmission
        {
            InternshipId = i.Id, Type = r.Type, FileUrl = $"/api/files/{a.Id}", FileName = a.FileName, FileSizeBytes = a.SizeBytes,
            FileSha256 = a.Sha256Hash, Version = (latest?.Version ?? 0) + 1
        };
        db.Reports.Add(rep);
        if (i.LecturerId is { } lid)
            notifier.Notify(lid, r.Type == ReportType.Proposal ? "Đề cương mới" : "Báo cáo mới", i.Student.User.FullName, "ReportSubmitted", rep.Id.ToString());
        await db.SaveChangesAsync(ct);
        return ToDto(rep);
    }

    public async Task<IReadOnlyList<ReportDto>> ListReportsAsync(Guid internshipId, CancellationToken ct)
    {
        var i = await internships.AuthorizeReadAsync(internshipId, ct);
        var items = await db.Reports.AsNoTracking().Where(x => x.InternshipId == i.Id).OrderBy(x => x.Type).ThenByDescending(x => x.Version).ToListAsync(ct);
        return items.Select(ToDto).ToList();
    }

    /// <summary>GV-04: duyệt đề cương, hoặc nhận xét báo cáo.</summary>
    public async Task<ReportDto> ReviewReportAsync(Guid id, ReportReviewRequest r, CancellationToken ct)
    {
        var rep = Guard.Found(await db.Reports.Include(x => x.Internship).FirstOrDefaultAsync(x => x.Id == id, ct), "Báo cáo");
        if (rep.Internship.Status is InternshipStatus.Cancelled or InternshipStatus.Rejected)
            throw new ConflictException("Hồ sơ thực tập đã bị hủy hoặc từ chối");
        if (rep.Internship.LecturerId != me.UserId) throw new ForbiddenException("Chỉ GVHD mới duyệt");
        if (rep.IsLocked || rep.Status == ReportStatus.Locked) throw new ConflictException("Tài liệu đã bị khóa, không thể nhận xét lại");
        if (await db.Reports.AnyAsync(x => x.InternshipId == rep.InternshipId && x.Type == rep.Type && x.Version > rep.Version, ct))
            throw new ConflictException("Chỉ được nhận xét phiên bản mới nhất của tài liệu");
        if (!r.Approve) Guard.Require(!string.IsNullOrWhiteSpace(r.Feedback), "Cần nhập góp ý khi yêu cầu sửa");
        rep.Status = r.Approve ? ReportStatus.Approved : ReportStatus.NeedsRevision;
        rep.Feedback = r.Feedback; rep.ReviewedByUserId = me.UserId; rep.ReviewedAt = clock.GetUtcNow().UtcDateTime;
        notifier.Notify(rep.Internship.StudentId, rep.Type == ReportType.Proposal ? "Kết quả duyệt đề cương" : "Nhận xét báo cáo",
            r.Approve ? "Đã duyệt" : $"Cần sửa: {r.Feedback}", "ReportReviewed", rep.Id.ToString());
        await db.SaveChangesAsync(ct);
        return ToDto(rep);
    }

    // ---- Lịch hẹn, phản hồi ----
    public async Task<Guid> CreateMeetingAsync(MeetingRequest r, CancellationToken ct)
    {
        var i = await internships.AuthorizeReadAsync(r.InternshipId, ct);
        if (i.Status is InternshipStatus.Draft or InternshipStatus.Rejected or InternshipStatus.Cancelled)
            throw new ConflictException("Không thể tạo lịch hẹn cho hồ sơ ở trạng thái này");
        if (i.LecturerId != me.UserId) throw new ForbiddenException("Chỉ GVHD mới tạo lịch hẹn");
        Guard.Require(r.ScheduledAt > new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc), "Thời gian lịch hẹn không hợp lệ");
        Guard.Require(!string.IsNullOrWhiteSpace(r.LocationOrLink), "Cần nhập địa điểm hoặc đường dẫn cuộc họp");
        Guard.Require(!string.IsNullOrWhiteSpace(r.Agenda), "Cần nhập nội dung trao đổi");
        var m = new Meeting
        {
            InternshipId = i.Id,
            LecturerId = me.GetRequiredUserId(),
            ScheduledAt = r.ScheduledAt.ToUniversalTime(),
            LocationOrLink = r.LocationOrLink.Trim(),
            Agenda = r.Agenda.Trim(),
            Minutes = string.IsNullOrWhiteSpace(r.Minutes) ? null : r.Minutes.Trim()
        };
        db.Meetings.Add(m);
        notifier.Notify(i.StudentId, "Lịch hẹn với GVHD", $"{m.ScheduledAt.AddHours(7):dd/MM/yyyy HH:mm} (GMT+7) - {m.LocationOrLink}", "Meeting", m.Id.ToString());
        await db.SaveChangesAsync(ct);
        return m.Id;
    }

    public async Task<IReadOnlyList<MeetingDto>> ListMeetingsAsync(Guid internshipId, CancellationToken ct)
    {
        var i = await internships.AuthorizeReadAsync(internshipId, ct);
        var items = await db.Meetings.AsNoTracking().Where(m => m.InternshipId == i.Id).OrderByDescending(m => m.ScheduledAt).ToListAsync(ct);
        return items.Select(ToDto).ToList();
    }

    public async Task<MeetingDto> UpdateMeetingAsync(Guid id, UpdateMeetingRequest r, CancellationToken ct)
    {
        var m = Guard.Found(await db.Meetings.Include(x => x.Internship).FirstOrDefaultAsync(x => x.Id == id, ct), "Lịch hẹn");
        if (m.Internship.Status is InternshipStatus.Cancelled or InternshipStatus.Rejected)
            throw new ConflictException("Hồ sơ thực tập đã bị hủy hoặc từ chối");
        if (me.Role != Role.Admin && m.Internship.LecturerId != me.UserId)
            throw new ForbiddenException("Chỉ GVHD phụ trách hoặc Giáo vụ mới cập nhật lịch hẹn");

        if (r.ScheduledAt.HasValue) m.ScheduledAt = r.ScheduledAt.Value.ToUniversalTime();
        if (!string.IsNullOrWhiteSpace(r.LocationOrLink)) m.LocationOrLink = r.LocationOrLink.Trim();
        if (!string.IsNullOrWhiteSpace(r.Agenda)) m.Agenda = r.Agenda.Trim();
        if (r.Minutes is not null) m.Minutes = string.IsNullOrWhiteSpace(r.Minutes) ? null : r.Minutes.Trim();
        m.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
        return ToDto(m);
    }

    public async Task SubmitFeedbackAsync(Guid internshipId, FeedbackRequest r, CancellationToken ct)
    {
        var i = await internships.LoadForUserAsync(internshipId, ct);
        if (me.Role != Role.Student || i.CompanyId is null) throw new ForbiddenException("Không thể đánh giá doanh nghiệp này");
        Guard.Require(r.Rating is >= 1 and <= 5, "Điểm đánh giá từ 1 đến 5");
        if (i.Status is not (InternshipStatus.Grading or InternshipStatus.Passed or InternshipStatus.Failed)) throw new ConflictException("Chỉ đánh giá sau khi kết thúc thực tập");
        if (await db.CompanyFeedbacks.AnyAsync(f => f.InternshipId == i.Id, ct)) throw new ConflictException("Bạn đã đánh giá rồi");
        db.CompanyFeedbacks.Add(new CompanyFeedback { InternshipId = i.Id, StudentId = i.StudentId, CompanyId = i.CompanyId.Value, Rating = r.Rating, Comment = r.Comment });
        await db.SaveChangesAsync(ct);
    }
}

public sealed record LaggingStudent(Guid InternshipId, string StudentName, string StudentCode, int MissingLogs);
