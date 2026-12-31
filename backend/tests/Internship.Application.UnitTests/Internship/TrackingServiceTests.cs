using Internship.Application.Services;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Internship.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.UnitTests.Workflow;

/// <summary>TDD kiểm thử nghiệp vụ Thành viên 4 — TrackingService (nhật ký tuần BR-11, cảnh báo BR-24, đề cương & báo cáo BR-12/BR-23, lịch hẹn, đánh giá DN).</summary>
public class TrackingServiceTests
{
    private sealed record Ctx(
        AppDbContext Db, FakeCurrentUser Me, FakeTimeProvider Clock, MemoryStorage Storage,
        FileService Files, InternshipService Internships, TrackingService Tracking);

    private static Ctx CreateCtx(DateTimeOffset? now = null)
    {
        var db = TestDb.Create();
        var me = new FakeCurrentUser();
        var clock = new FakeTimeProvider(now ?? new DateTimeOffset(2026, 12, 10, 8, 0, 0, TimeSpan.Zero));
        var storage = new MemoryStorage();
        var notifier = new Notifier(db, me);
        var periods = new PeriodService(db, notifier, clock, me);
        var files = new FileService(db, me, storage, TestDb.CreateInternshipService(db, me));
        var internships = new InternshipService(db, me, notifier, periods, clock);
        var tracking = new TrackingService(db, me, notifier, internships, files, clock);
        return new Ctx(db, me, clock, storage, files, internships, tracking);
    }

    private static async Task<Guid> UploadFileAsync(FileService files, string name, string category)
    {
        using var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes($"sample-{name}"));
        var dto = await files.UploadAsync(ms, name, ms.Length, category, default);
        return dto.Id;
    }

    [Fact]
    public async Task Weekly_logs_mark_late_after_sunday_lock_approved_and_resubmit_needs_revision_BR11()
    {
        // StartDate Thứ Hai 07/12/2026 -> Tuần 1 hạn 13/12/2026 16:59:59 UTC
        var c = CreateCtx(new DateTimeOffset(2026, 12, 11, 10, 0, 0, TimeSpan.Zero));
        var (uSv, sv) = TestDb.AddStudent(c.Db, "sv_log");
        var (uGv, _) = TestDb.AddLecturer(c.Db, "gv_log");
        var (company, uMentor, _) = TestDb.AddCompany(c.Db);
        var (_, uOtherMentor, _) = TestDb.AddCompany(c.Db, "Khác Corp", "0309998881");

        var period = TestDb.AddPeriod(c.Db, InternshipType.Tttn);
        period.StartDate = new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc);
        period.EndDate = new DateTime(2027, 2, 14, 0, 0, 0, DateTimeKind.Utc); // 10 tuần
        period.ReportDeadline = new DateTime(2027, 2, 20, 0, 0, 0, DateTimeKind.Utc);

        var i = TestDb.AddInternship(c.Db, period, sv, InternshipStatus.Active);
        i.LecturerId = uGv.Id;
        i.CompanyId = company.Id;
        await c.Db.SaveChangesAsync();

        c.Me.UserId = uSv.Id;
        c.Me.Role = Role.Student;

        // Nộp tuần 2 quá sớm (chưa đến ngày bắt đầu tuần 2 = 14/12) -> chặn
        await Assert.ThrowsAsync<BadRequestException>(() =>
            c.Tracking.SubmitLogAsync(i.Id, new WeeklyLogRequest(2, "Task 2", "Result 2", null, null, null), default));

        // Nộp tuần 1 đúng hạn -> Submitted, IsLate = false
        var log1 = await c.Tracking.SubmitLogAsync(i.Id, new WeeklyLogRequest(1, "Tìm hiểu codebase", "Hoàn thành", null, "Viết API", null), default);
        Assert.False(log1.IsLate);
        Assert.Equal(WeeklyLogStatus.Submitted, log1.Status);

        // Mentor của DN khác không được xác nhận
        c.Me.UserId = uOtherMentor.Id;
        c.Me.Role = Role.CompanyMember;
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            c.Tracking.MentorConfirmAsync(log1.Id, new MentorConfirmRequest(true, "OK"), default));

        // Mentor đúng DN xác nhận (NTD-09)
        c.Me.UserId = uMentor.Id;
        c.Me.Role = Role.CompanyMember;
        await c.Tracking.MentorConfirmAsync(log1.Id, new MentorConfirmRequest(true, "Chăm chỉ"), default);
        Assert.True((await c.Db.WeeklyLogs.FirstAsync(l => l.Id == log1.Id)).MentorConfirmed);

        // GVHD yêu cầu bổ sung (bắt buộc comment) -> SV nộp lại sau hạn Chủ nhật (14/12) -> Late và quay lại hàng đợi chờ duyệt
        c.Me.UserId = uGv.Id;
        c.Me.Role = Role.Lecturer;
        await Assert.ThrowsAsync<BadRequestException>(() =>
            c.Tracking.ReviewLogAsync(log1.Id, new LogReviewRequest(false, ""), default));
        await c.Tracking.ReviewLogAsync(log1.Id, new LogReviewRequest(false, "Bổ sung ảnh minh chứng"), default);

        c.Clock.SetUtcNow(new DateTimeOffset(2026, 12, 14, 9, 0, 0, TimeSpan.Zero));
        c.Me.UserId = uSv.Id;
        c.Me.Role = Role.Student;
        var log1Resubmit = await c.Tracking.SubmitLogAsync(i.Id, new WeeklyLogRequest(1, "Đã bổ sung", "Đầy đủ", null, null, null), default);
        Assert.True(log1Resubmit.IsLate);
        Assert.Equal(WeeklyLogStatus.Late, log1Resubmit.Status);
        Assert.Null(log1Resubmit.LecturerComment);

        // GVHD xem hàng đợi pending & duyệt Đạt -> khóa sửa
        c.Me.UserId = uGv.Id;
        c.Me.Role = Role.Lecturer;
        Assert.Single(await c.Tracking.PendingLogsForLecturerAsync(default));
        var approved = await c.Tracking.ReviewLogAsync(log1.Id, new LogReviewRequest(true, "Tốt"), default);
        Assert.Equal(WeeklyLogStatus.Approved, approved.Status);

        c.Me.UserId = uSv.Id;
        c.Me.Role = Role.Student;
        await Assert.ThrowsAsync<ConflictException>(() =>
            c.Tracking.SubmitLogAsync(i.Id, new WeeklyLogRequest(1, "Sửa lại", "Test", null, null, null), default));
    }

    [Fact]
    public async Task Lagging_students_flags_only_active_students_missing_at_least_two_overdue_weeks_BR24()
    {
        // StartDate 07/12/2026 -> 2 tuần đã qua hạn khi đồng hồ ở 22/12/2026 (hạn tuần 1: 13/12, tuần 2: 20/12)
        var c = CreateCtx(new DateTimeOffset(2026, 12, 22, 8, 0, 0, TimeSpan.Zero));
        var (uGv1, _) = TestDb.AddLecturer(c.Db, "gv_lag1");
        var (uGv2, _) = TestDb.AddLecturer(c.Db, "gv_lag2");
        var (_, svMissing2) = TestDb.AddStudent(c.Db, "sv_miss2");
        var (_, svMissing1) = TestDb.AddStudent(c.Db, "sv_miss1");
        var (_, svOtherGv) = TestDb.AddStudent(c.Db, "sv_othergv");

        var period = TestDb.AddPeriod(c.Db, InternshipType.Ttcs);
        period.StartDate = new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc);
        period.EndDate = new DateTime(2027, 1, 25, 0, 0, 0, DateTimeKind.Utc); // 7 tuần

        var iMiss2 = TestDb.AddInternship(c.Db, period, svMissing2, InternshipStatus.Active);
        iMiss2.LecturerId = uGv1.Id;

        var iMiss1 = TestDb.AddInternship(c.Db, period, svMissing1, InternshipStatus.Active);
        iMiss1.LecturerId = uGv1.Id;
        c.Db.WeeklyLogs.Add(new WeeklyLog { InternshipId = iMiss1.Id, WeekNo = 1, TasksDone = "W1", Results = "OK" });

        var iOther = TestDb.AddInternship(c.Db, period, svOtherGv, InternshipStatus.Active);
        iOther.LecturerId = uGv2.Id;
        await c.Db.SaveChangesAsync();

        c.Me.UserId = uGv1.Id;
        c.Me.Role = Role.Lecturer;
        var laggingForGv1 = await c.Tracking.LaggingAsync(default);
        var only = Assert.Single(laggingForGv1);
        Assert.Equal(iMiss2.Id, only.InternshipId);
        Assert.Equal(2, only.MissingLogs);
    }

    [Fact]
    public async Task Reports_enforce_proposal_approval_80_percent_logs_and_deadline_BR12_BR23()
    {
        var c = CreateCtx(new DateTimeOffset(2027, 1, 20, 8, 0, 0, TimeSpan.Zero));
        var (uSv, sv) = TestDb.AddStudent(c.Db, "sv_rep");
        var (uGv, _) = TestDb.AddLecturer(c.Db, "gv_rep");
        var period = TestDb.AddPeriod(c.Db, InternshipType.Tttn);
        period.StartDate = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
        period.EndDate = new DateTime(2027, 1, 10, 0, 0, 0, DateTimeKind.Utc); // 70 ngày = 10 tuần
        period.ReportDeadline = new DateTime(2027, 1, 25, 0, 0, 0, DateTimeKind.Utc);

        var i = TestDb.AddInternship(c.Db, period, sv, InternshipStatus.Active);
        i.LecturerId = uGv.Id;
        for (int w = 1; w <= 7; w++) // 7/10 = 70% (< 80%)
            c.Db.WeeklyLogs.Add(new WeeklyLog { InternshipId = i.Id, WeekNo = w, TasksDone = $"W{w}", Results = "OK" });
        await c.Db.SaveChangesAsync();

        c.Me.UserId = uSv.Id;
        c.Me.Role = Role.Student;

        var p1File = await UploadFileAsync(c.Files, "decuong_v1.pdf", "proposal");
        var prop1 = await c.Tracking.SubmitReportAsync(new ReportRequest(i.Id, ReportType.Proposal, p1File), default);
        Assert.Equal(1, prop1.Version);

        // GV yêu cầu sửa -> SV nộp v2 -> GV duyệt -> chặn nộp v3
        c.Me.UserId = uGv.Id;
        c.Me.Role = Role.Lecturer;
        await c.Tracking.ReviewReportAsync(prop1.Id, new ReportReviewRequest(false, "Bổ sung phạm vi"), default);

        c.Me.UserId = uSv.Id;
        c.Me.Role = Role.Student;
        var p2File = await UploadFileAsync(c.Files, "decuong_v2.pdf", "proposal");
        var prop2 = await c.Tracking.SubmitReportAsync(new ReportRequest(i.Id, ReportType.Proposal, p2File), default);
        Assert.Equal(2, prop2.Version);

        // Chưa duyệt đề cương và mới 70% log -> chặn FinalReport
        var finalFile1 = await UploadFileAsync(c.Files, "baocao_v1.pdf", "report");
        await Assert.ThrowsAsync<ConflictException>(() =>
            c.Tracking.SubmitReportAsync(new ReportRequest(i.Id, ReportType.FinalReport, finalFile1), default));

        // Duyệt đề cương nhưng mới 70% nhật ký -> vẫn chặn BR-12
        c.Me.UserId = uGv.Id;
        c.Me.Role = Role.Lecturer;
        await c.Tracking.ReviewReportAsync(prop2.Id, new ReportReviewRequest(true, "Đạt"), default);

        c.Me.UserId = uSv.Id;
        c.Me.Role = Role.Student;
        var p3File = await UploadFileAsync(c.Files, "decuong_v3.pdf", "proposal");
        await Assert.ThrowsAsync<ConflictException>(() =>
            c.Tracking.SubmitReportAsync(new ReportRequest(i.Id, ReportType.Proposal, p3File), default));
        await Assert.ThrowsAsync<ConflictException>(() =>
            c.Tracking.SubmitReportAsync(new ReportRequest(i.Id, ReportType.FinalReport, finalFile1), default));

        // Nộp thêm tuần 8 (gắn Late vẫn được tính theo BR-23 -> 8/10 = 80%) -> nộp FinalReport thành công
        c.Db.WeeklyLogs.Add(new WeeklyLog { InternshipId = i.Id, WeekNo = 8, TasksDone = "W8", Results = "OK", IsLate = true, Status = WeeklyLogStatus.Late });
        await c.Db.SaveChangesAsync();

        var final1 = await c.Tracking.SubmitReportAsync(new ReportRequest(i.Id, ReportType.FinalReport, finalFile1), default);
        Assert.Equal(ReportType.FinalReport, final1.Type);
        Assert.Equal(1, final1.Version);

        // Quá ReportDeadline -> chặn nộp bản mới
        c.Clock.SetUtcNow(new DateTimeOffset(2027, 1, 26, 8, 0, 0, TimeSpan.Zero));
        var finalFile2 = await UploadFileAsync(c.Files, "baocao_v2.pdf", "report");
        await Assert.ThrowsAsync<ConflictException>(() =>
            c.Tracking.SubmitReportAsync(new ReportRequest(i.Id, ReportType.FinalReport, finalFile2), default));
    }

    [Fact]
    public async Task Meetings_and_company_feedback_enforce_roles_status_and_rating_bounds()
    {
        var c = CreateCtx();
        var (uSv, sv) = TestDb.AddStudent(c.Db, "sv_meet");
        var (uGv, _) = TestDb.AddLecturer(c.Db, "gv_meet");
        var (uOtherGv, _) = TestDb.AddLecturer(c.Db, "gv_other");
        var (company, _, _) = TestDb.AddCompany(c.Db);
        var period = TestDb.AddPeriod(c.Db, InternshipType.Ttcs);
        var i = TestDb.AddInternship(c.Db, period, sv, InternshipStatus.Active);
        i.LecturerId = uGv.Id;
        i.CompanyId = company.Id;
        await c.Db.SaveChangesAsync();

        // GV khác không được tạo lịch hẹn
        c.Me.UserId = uOtherGv.Id;
        c.Me.Role = Role.Lecturer;
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            c.Tracking.CreateMeetingAsync(new MeetingRequest(i.Id, DateTime.UtcNow.AddDays(1), "Zoom", "Góp ý tuần 2", null), default));

        c.Me.UserId = uGv.Id;
        c.Me.Role = Role.Lecturer;
        var mid = await c.Tracking.CreateMeetingAsync(new MeetingRequest(i.Id, DateTime.UtcNow.AddDays(1), "Phòng B201", "Duyệt tiến độ", null), default);
        var updatedMeeting = await c.Tracking.UpdateMeetingAsync(mid, new UpdateMeetingRequest(null, null, null, "SV tiến bộ tốt"), default);
        Assert.Equal("SV tiến bộ tốt", updatedMeeting.Minutes);
        var json = System.Text.Json.JsonSerializer.Serialize(updatedMeeting, System.Text.Json.JsonSerializerOptions.Web);
        var roundTrip = System.Text.Json.JsonSerializer.Deserialize<MeetingDto>(json, System.Text.Json.JsonSerializerOptions.Web);
        Assert.Equal("SV tiến bộ tốt", roundTrip?.Minutes);

        // Khi đang Active -> chưa được đánh giá DN
        c.Me.UserId = uSv.Id;
        c.Me.Role = Role.Student;
        await Assert.ThrowsAsync<ConflictException>(() =>
            c.Tracking.SubmitFeedbackAsync(i.Id, new FeedbackRequest(5, "Rất tốt"), default));

        i.Status = InternshipStatus.Passed;
        await c.Db.SaveChangesAsync();

        await Assert.ThrowsAsync<BadRequestException>(() =>
            c.Tracking.SubmitFeedbackAsync(i.Id, new FeedbackRequest(6, "Quá 5 sao"), default));

        await c.Tracking.SubmitFeedbackAsync(i.Id, new FeedbackRequest(5, "Mentor nhiệt tình"), default);
        Assert.Single(await c.Db.CompanyFeedbacks.ToListAsync());

        // Không được đánh giá lần 2
        await Assert.ThrowsAsync<ConflictException>(() =>
            c.Tracking.SubmitFeedbackAsync(i.Id, new FeedbackRequest(4, "Đánh giá lại"), default));
    }

    [Fact]
    public async Task SubmitLog_blocks_foreign_attachment_IDOR_and_auto_activates_on_start_date()
    {
        var c = CreateCtx(new DateTimeOffset(2026, 12, 10, 8, 0, 0, TimeSpan.Zero));
        var (uSvA, svA) = TestDb.AddStudent(c.Db, "sv_idor_a");
        var (uSvB, _) = TestDb.AddStudent(c.Db, "sv_idor_b");
        var (uGv, _) = TestDb.AddLecturer(c.Db, "gv_idor");
        var period = TestDb.AddPeriod(c.Db, InternshipType.Ttcs);
        period.StartDate = new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc);
        period.EndDate = new DateTime(2027, 1, 25, 0, 0, 0, DateTimeKind.Utc);

        // Hồ sơ đang Approved và đã qua StartDate -> SubmitLogAsync tự gọi RefreshStatusesAsync để chuyển Active
        var i = TestDb.AddInternship(c.Db, period, svA, InternshipStatus.Approved);
        i.StartDate = period.StartDate;
        i.EndDate = period.EndDate;
        i.LecturerId = uGv.Id;
        await c.Db.SaveChangesAsync();

        c.Me.UserId = uSvB.Id;
        c.Me.Role = Role.Student;
        var foreignFileId = await UploadFileAsync(c.Files, "svb_log.pdf", "log");

        c.Me.UserId = uSvA.Id;
        c.Me.Role = Role.Student;
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            c.Tracking.SubmitLogAsync(i.Id, new WeeklyLogRequest(1, "Công việc", "Kết quả", null, null, foreignFileId), default));

        var ownFileId = await UploadFileAsync(c.Files, "sva_log.pdf", "log");
        var created = await c.Tracking.SubmitLogAsync(i.Id, new WeeklyLogRequest(1, "Công việc", "Kết quả", null, null, ownFileId), default);
        Assert.Equal($"/api/files/{ownFileId}", created.AttachmentUrl);
        Assert.Equal(InternshipStatus.Active, (await c.Db.Internships.FirstAsync(x => x.Id == i.Id)).Status);
    }

    [Fact]
    public async Task Reports_accept_locked_proposal_and_block_modifying_locked_reports()
    {
        var c = CreateCtx(new DateTimeOffset(2027, 1, 20, 8, 0, 0, TimeSpan.Zero));
        var (uSv, sv) = TestDb.AddStudent(c.Db, "sv_locked_rep");
        var (uGv, _) = TestDb.AddLecturer(c.Db, "gv_locked_rep");
        var period = TestDb.AddPeriod(c.Db, InternshipType.Tttn);
        period.StartDate = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
        period.EndDate = new DateTime(2027, 1, 10, 0, 0, 0, DateTimeKind.Utc);
        period.ReportDeadline = new DateTime(2027, 1, 25, 0, 0, 0, DateTimeKind.Utc);

        var i = TestDb.AddInternship(c.Db, period, sv, InternshipStatus.Active);
        i.StartDate = period.StartDate;
        i.EndDate = period.EndDate;
        i.LecturerId = uGv.Id;
        for (int w = 1; w <= 8; w++)
            c.Db.WeeklyLogs.Add(new WeeklyLog { InternshipId = i.Id, WeekNo = w, TasksDone = $"W{w}", Results = "OK" });
        var lockedProposal = new ReportSubmission
        {
            InternshipId = i.Id, Type = ReportType.Proposal, FileUrl = "/api/files/prop-lock",
            FileName = "decuong.pdf", FileSizeBytes = 1024, FileSha256 = "abc",
            Version = 1, Status = ReportStatus.Locked, IsLocked = true
        };
        c.Db.Reports.Add(lockedProposal);
        await c.Db.SaveChangesAsync();

        c.Me.UserId = uGv.Id;
        c.Me.Role = Role.Lecturer;
        await Assert.ThrowsAsync<ConflictException>(() =>
            c.Tracking.ReviewReportAsync(lockedProposal.Id, new ReportReviewRequest(false, "Thử mở sửa"), default));

        c.Me.UserId = uSv.Id;
        c.Me.Role = Role.Student;
        var extraProp = await UploadFileAsync(c.Files, "prop_new.pdf", "proposal");
        await Assert.ThrowsAsync<ConflictException>(() =>
            c.Tracking.SubmitReportAsync(new ReportRequest(i.Id, ReportType.Proposal, extraProp), default));

        var finalFile = await UploadFileAsync(c.Files, "final.pdf", "report");
        var submitted = await c.Tracking.SubmitReportAsync(new ReportRequest(i.Id, ReportType.FinalReport, finalFile), default);
        Assert.Equal(ReportType.FinalReport, submitted.Type);
    }

    [Fact]
    public async Task CreateMeeting_validates_required_location_and_agenda()
    {
        var c = CreateCtx();
        var (_, sv) = TestDb.AddStudent(c.Db, "sv_mval");
        var (uGv, _) = TestDb.AddLecturer(c.Db, "gv_mval");
        var period = TestDb.AddPeriod(c.Db, InternshipType.Ttcs);
        var i = TestDb.AddInternship(c.Db, period, sv, InternshipStatus.Active);
        i.LecturerId = uGv.Id;
        await c.Db.SaveChangesAsync();

        c.Me.UserId = uGv.Id;
        c.Me.Role = Role.Lecturer;
        await Assert.ThrowsAsync<BadRequestException>(() =>
            c.Tracking.CreateMeetingAsync(new MeetingRequest(i.Id, DateTime.UtcNow.AddDays(1), "   ", "Nội dung", null), default));
        await Assert.ThrowsAsync<BadRequestException>(() =>
            c.Tracking.CreateMeetingAsync(new MeetingRequest(i.Id, DateTime.UtcNow.AddDays(1), "Zoom", "  ", null), default));
    }

    [Fact]
    public async Task Cancelled_internship_excluded_from_pending_logs_and_blocks_review_meeting_and_mentor()
    {
        var c = CreateCtx();
        var (_, sv) = TestDb.AddStudent(c.Db, "sv_can_guard");
        var (uGv, _) = TestDb.AddLecturer(c.Db, "gv_can_guard");
        var (company, uMentor, _) = TestDb.AddCompany(c.Db, "Guard Corp", "0304445556");
        var period = TestDb.AddPeriod(c.Db, InternshipType.Ttcs);
        var i = TestDb.AddInternship(c.Db, period, sv, InternshipStatus.Cancelled);
        i.LecturerId = uGv.Id;
        i.CompanyId = company.Id;
        var log = new WeeklyLog { InternshipId = i.Id, WeekNo = 1, TasksDone = "Task", Results = "OK" };
        c.Db.WeeklyLogs.Add(log);
        await c.Db.SaveChangesAsync();

        c.Me.UserId = uGv.Id;
        c.Me.Role = Role.Lecturer;
        Assert.Empty(await c.Tracking.PendingLogsForLecturerAsync(default));
        await Assert.ThrowsAsync<ConflictException>(() =>
            c.Tracking.ReviewLogAsync(log.Id, new LogReviewRequest(true, "Đạt"), default));
        await Assert.ThrowsAsync<ConflictException>(() =>
            c.Tracking.CreateMeetingAsync(new MeetingRequest(i.Id, DateTime.UtcNow.AddDays(1), "Zoom", "Gặp SV", null), default));

        c.Me.UserId = uMentor.Id;
        c.Me.Role = Role.CompanyMember;
        await Assert.ThrowsAsync<ConflictException>(() =>
            c.Internships.AssignMentorAsync(i.Id, uMentor.Id, default));
    }

    [Fact]
    public async Task Report_and_meeting_guards_block_obsolete_versions_deadline_proposals_and_cancelled_internships()
    {
        var c = CreateCtx(new DateTimeOffset(2027, 1, 20, 8, 0, 0, TimeSpan.Zero));
        var (uSv, sv) = TestDb.AddStudent(c.Db, "sv_rep_g");
        var (uGv, _) = TestDb.AddLecturer(c.Db, "gv_rep_g");
        var period = TestDb.AddPeriod(c.Db, InternshipType.Tttn);
        period.StartDate = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
        period.EndDate = new DateTime(2027, 1, 10, 0, 0, 0, DateTimeKind.Utc);
        period.ReportDeadline = new DateTime(2027, 1, 25, 0, 0, 0, DateTimeKind.Utc);

        var i = TestDb.AddInternship(c.Db, period, sv, InternshipStatus.Active);
        i.StartDate = period.StartDate;
        i.EndDate = period.EndDate;
        i.LecturerId = uGv.Id;
        await c.Db.SaveChangesAsync();

        c.Me.UserId = uSv.Id; c.Me.Role = Role.Student;
        var p1File = await UploadFileAsync(c.Files, "prop_v1.pdf", "proposal");
        var p1 = await c.Tracking.SubmitReportAsync(new ReportRequest(i.Id, ReportType.Proposal, p1File), default);
        var p2File = await UploadFileAsync(c.Files, "prop_v2.pdf", "proposal");
        var p2 = await c.Tracking.SubmitReportAsync(new ReportRequest(i.Id, ReportType.Proposal, p2File), default);

        // Chặn GVHD nhận xét bản v1 cũ khi đã có v2
        c.Me.UserId = uGv.Id; c.Me.Role = Role.Lecturer;
        await Assert.ThrowsAsync<ConflictException>(() => c.Tracking.ReviewReportAsync(p1.Id, new ReportReviewRequest(true, "OK"), default));

        var meetId = await c.Tracking.CreateMeetingAsync(new MeetingRequest(i.Id, DateTime.UtcNow.AddDays(1), "Phòng A", "Trao đổi", null), default);

        // Nếu hủy hồ sơ -> Dashboard không đếm log/đề cương chờ, và chặn ReviewReport / UpdateMeeting
        c.Db.WeeklyLogs.Add(new WeeklyLog { InternshipId = i.Id, WeekNo = 1, TasksDone = "Task", Results = "OK" });
        await c.Db.SaveChangesAsync();
        i.Status = InternshipStatus.Cancelled;
        await c.Db.SaveChangesAsync();

        var dash = new DashboardService(c.Db, c.Me, new Notifier(c.Db, c.Me), c.Tracking);
        var stats = await dash.LecturerAsync(default);
        var json = System.Text.Json.JsonSerializer.Serialize(stats);
        Assert.Contains("\"pendingLogs\":0", json);
        Assert.Contains("\"pendingProposals\":0", json);

        await Assert.ThrowsAsync<ConflictException>(() => c.Tracking.ReviewReportAsync(p2.Id, new ReportReviewRequest(true, "OK"), default));
        await Assert.ThrowsAsync<ConflictException>(() => c.Tracking.UpdateMeetingAsync(meetId, new UpdateMeetingRequest(null, null, null, "Biên bản"), default));

        // Quá ReportDeadline / Grading -> chặn nộp Proposal mới
        i.Status = InternshipStatus.Active;
        await c.Db.SaveChangesAsync();
        c.Clock.SetUtcNow(new DateTimeOffset(2027, 1, 26, 8, 0, 0, TimeSpan.Zero));
        c.Me.UserId = uSv.Id; c.Me.Role = Role.Student;
        var pLateFile = await UploadFileAsync(c.Files, "prop_late.pdf", "proposal");
        await Assert.ThrowsAsync<ConflictException>(() => c.Tracking.SubmitReportAsync(new ReportRequest(i.Id, ReportType.Proposal, pLateFile), default));
    }

    [Fact]
    public async Task Log_trim_mentor_unconfirm_guard_and_meeting_date_validation()
    {
        var c = CreateCtx(new DateTimeOffset(2026, 12, 10, 8, 0, 0, TimeSpan.Zero));
        var (uSv, sv) = TestDb.AddStudent(c.Db, "sv_edge");
        var (uGv, _) = TestDb.AddLecturer(c.Db, "gv_edge");
        var (co, uMentor, _) = TestDb.AddCompany(c.Db);
        var period = TestDb.AddPeriod(c.Db, InternshipType.Ttcs);
        period.StartDate = new DateTime(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc);
        period.EndDate = new DateTime(2027, 1, 25, 0, 0, 0, DateTimeKind.Utc);

        var i = TestDb.AddInternship(c.Db, period, sv, InternshipStatus.Active);
        i.LecturerId = uGv.Id;
        i.CompanyId = co.Id;
        await c.Db.SaveChangesAsync();

        c.Me.UserId = uSv.Id; c.Me.Role = Role.Student;
        var log = await c.Tracking.SubmitLogAsync(i.Id, new WeeklyLogRequest(1, "  Làm API  ", "  Xong test  ", "   ", "  Tuần 2  ", null), default);
        Assert.Equal("Làm API", log.TasksDone);
        Assert.Equal("Xong test", log.Results);
        Assert.Null(log.Difficulties);
        Assert.Equal("Tuần 2", log.NextWeekPlan);

        c.Me.UserId = uGv.Id; c.Me.Role = Role.Lecturer;
        await Assert.ThrowsAsync<BadRequestException>(() =>
            c.Tracking.CreateMeetingAsync(new MeetingRequest(i.Id, DateTime.MinValue, "Phòng A", "Nội dung", null), default));
        await c.Tracking.ReviewLogAsync(log.Id, new LogReviewRequest(true, "Đạt"), default);

        // Không cho phép Mentor hủy xác nhận sau khi GVHD đã duyệt Đạt
        c.Me.UserId = uMentor.Id; c.Me.Role = Role.CompanyMember;
        await Assert.ThrowsAsync<ConflictException>(() =>
            c.Tracking.MentorConfirmAsync(log.Id, new MentorConfirmRequest(false, "Hủy xác nhận"), default));
    }
}
