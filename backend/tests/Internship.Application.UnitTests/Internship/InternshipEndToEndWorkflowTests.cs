using Internship.Application.Services;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.UnitTests.Workflow;

/// <summary>
/// Kiểm thử E2E liên thông đa module TV2 → TV3 → TV4 → TV5 → TV1:
/// Mở đợt → Ứng tuyển & Offer 72h → Đăng ký, duyệt, phân công → Đề cương, Nhật ký (>=80%), Lịch hẹn, Báo cáo → Chấm & Khóa điểm → Chứng nhận Blockchain.
/// </summary>
public class InternshipEndToEndWorkflowTests
{
    private sealed record Suite(
        Infrastructure.Persistence.AppDbContext Db,
        FakeCurrentUser Me,
        FakeTimeProvider Clock,
        FakeChain Chain,
        PeriodService Periods,
        ApplicationService Applications,
        InternshipService Internships,
        TrackingService Tracking,
        EvaluationService Evaluations,
        BlockchainService Blockchain,
        FileService Files);

    private static Suite CreateSuite(DateTimeOffset startUtc)
    {
        var db = TestDb.Create();
        var me = new FakeCurrentUser();
        var clock = new FakeTimeProvider(startUtc);
        var notifier = new Notifier(db, me);
        var storage = new MemoryStorage();
        var files = new FileService(db, me, storage);
        var periods = new PeriodService(db, notifier, clock, me);
        var applications = new ApplicationService(db, me, notifier, periods, clock);
        var internships = new InternshipService(db, me, notifier, periods, clock);
        var tracking = new TrackingService(db, me, notifier, internships, files, clock);
        var evaluations = new EvaluationService(db, me, notifier, internships, files, clock);
        var chain = new FakeChain();
        var blockchain = new BlockchainService(db, me, notifier, chain, storage, clock, files);
        return new Suite(db, me, clock, chain, periods, applications, internships, tracking, evaluations, blockchain, files);
    }

    private static async Task<Guid> UploadSampleAsync(FileService files, string fileName, string category)
    {
        using var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes($"content-{fileName}"));
        return (await files.UploadAsync(ms, fileName, ms.Length, category, default)).Id;
    }

    [Fact]
    public async Task Full_lifecycle_offer_to_blockchain_certificate_across_TV2_TV3_TV4_TV5_TV1()
    {
        // Mốc 0: Thứ Hai 07/12/2026 — đang mở đăng ký (01/12..20/12), thực tập 10 tuần (04/01/2027..15/03/2027)
        var s = CreateSuite(new DateTimeOffset(2026, 12, 7, 8, 0, 0, TimeSpan.Zero));
        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin", FullName = "Giáo vụ Khoa", Role = Role.Admin };
        s.Db.Users.Add(admin);
        var (uSv, sv) = TestDb.AddStudent(s.Db, "0022410001", credits: 118, passedTtcs: true);
        sv.CvShareConsent = true;
        sv.CvUrl = "/api/files/cv-001";
        var (uGvhd, _) = TestDb.AddLecturer(s.Db, "GV001", specialization: "CNTT");
        var (uGvpb, _) = TestDb.AddLecturer(s.Db, "GV002", specialization: "CNTT");
        var (company, uHrMentor, _) = TestDb.AddCompany(s.Db, "TMA Solutions", "0301234567");
        await s.Db.SaveChangesAsync();

        // ---- TV2: Giáo vụ tạo & mở đợt TTTN ----
        s.Me.UserId = admin.Id; s.Me.Role = Role.Admin;
        var periodDto = await s.Periods.CreateAsync(new PeriodRequest(
            "TTTN HK1 2026-2027",
            InternshipType.Tttn,
            new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 20, 23, 59, 0, DateTimeKind.Utc),
            new DateTime(2027, 1, 4, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2027, 3, 15, 0, 0, 0, DateTimeKind.Utc), // 70 ngày = 10 tuần
            new DateTime(2027, 3, 20, 23, 59, 0, DateTimeKind.Utc),
            new DateTime(2027, 3, 28, 23, 59, 0, DateTimeKind.Utc),
            null), default);
        await s.Periods.OpenAsync(periodDto.Id, default);
        var period = await s.Db.Periods.FirstAsync(p => p.Id == periodDto.Id);
        var jobPost = TestDb.AddJobPost(s.Db, period, company, quota: 1, acceptedCount: 0, status: JobPostStatus.Open,
            deadline: new DateTime(2026, 12, 19, 23, 59, 0, DateTimeKind.Utc));
        await s.Db.SaveChangesAsync();

        // ---- TV3: SV kiểm tra điều kiện, ứng tuyển, NTD gửi Offer, SV chấp nhận -> sinh Internships Pending ----
        s.Me.UserId = uSv.Id; s.Me.Role = Role.Student;
        Assert.True((await s.Periods.CheckEligibilityAsync(uSv.Id, period.Id, default)).Eligible);
        var appDto = await s.Applications.ApplyAsync(new ApplyRequest(jobPost.Id, null, "Em muốn thực tập .NET"), default);

        s.Me.UserId = uHrMentor.Id; s.Me.Role = Role.CompanyMember;
        await s.Applications.DecideAsync(appDto.Id, new ApplicationDecisionRequest(ApplicationStatus.UnderReview, null, null, null, null), default);
        await s.Applications.DecideAsync(appDto.Id, OfferRequest(uHrMentor.Id, period), default);

        s.Me.UserId = uSv.Id; s.Me.Role = Role.Student;
        var internshipId = await s.Applications.AcceptOfferAsync(appDto.Id, default);
        var offerInternship = await s.Db.Internships.FirstAsync(i => i.Id == internshipId);
        Assert.Equal("Backend Intern", offerInternship.PositionTitle);
        Assert.Equal(uHrMentor.Id, offerInternship.MentorUserId);
        Assert.Equal(period.StartDate, offerInternship.StartDate);
        Assert.Equal(period.EndDate, offerInternship.EndDate);
        Assert.Equal(JobPostStatus.QuotaReached, (await s.Db.JobPosts.FirstAsync(j => j.Id == jobPost.Id)).Status);

        // ---- TV4 (Giai đoạn duyệt & phân công) ----
        s.Me.UserId = admin.Id; s.Me.Role = Role.Admin;
        var approved = await s.Internships.ApproveAsync(internshipId, new ReviewRequest("Hồ sơ hợp lệ", null), default);
        Assert.Equal(InternshipStatus.Approved, approved.Status);
        await s.Internships.AssignAsync(internshipId, new AssignRequest(uGvhd.Id, uGvpb.Id), default);

        s.Me.UserId = uHrMentor.Id; s.Me.Role = Role.CompanyMember;
        await s.Internships.AssignMentorAsync(internshipId, uHrMentor.Id, default);

        // Đến StartDate (04/01/2027) -> Approved tự chuyển Active
        s.Clock.SetUtcNow(new DateTimeOffset(2027, 1, 5, 9, 0, 0, TimeSpan.Zero));
        s.Me.UserId = uSv.Id; s.Me.Role = Role.Student;
        Assert.Equal(InternshipStatus.Active, (await s.Internships.GetAsync(internshipId, default)).Status);

        // SV nộp đề cương -> GVHD duyệt
        var propAttachment = await UploadSampleAsync(s.Files, "decuong.pdf", "proposal");
        var prop = await s.Tracking.SubmitReportAsync(new ReportRequest(internshipId, ReportType.Proposal, propAttachment), default);
        s.Me.UserId = uGvhd.Id; s.Me.Role = Role.Lecturer;
        await s.Tracking.ReviewReportAsync(prop.Id, new ReportReviewRequest(true, "Đề cương đạt yêu cầu"), default);

        // SV nộp 8/10 nhật ký tuần (đạt 80%, trong đó tuần 1 nộp trễ -> kiểm chứng BR-23)
        for (int w = 1; w <= 8; w++)
        {
            // Với w=1 tại ngày 25/02/2027 là trễ hạn; các tuần còn lại nộp trong khung tuần hoặc cuối tuần 8
            s.Clock.SetUtcNow(new DateTimeOffset(new DateTime(2027, 1, 4, 0, 0, 0, DateTimeKind.Utc).AddDays((w - 1) * 7 + (w == 1 ? 8 : 3))));
            s.Me.UserId = uSv.Id; s.Me.Role = Role.Student;
            var logDto = await s.Tracking.SubmitLogAsync(internshipId, new WeeklyLogRequest(w, $"Task tuần {w}", $"Done tuần {w}", null, null, null), default);
            if (w == 1) Assert.True(logDto.IsLate);

            s.Me.UserId = uHrMentor.Id; s.Me.Role = Role.CompanyMember;
            await s.Tracking.MentorConfirmAsync(logDto.Id, new MentorConfirmRequest(true, "Xác nhận"), default);

            s.Me.UserId = uGvhd.Id; s.Me.Role = Role.Lecturer;
            await s.Tracking.ReviewLogAsync(logDto.Id, new LogReviewRequest(true, "Đạt"), default);
        }

        // GVHD tạo lịch hẹn & ghi biên bản
        s.Me.UserId = uGvhd.Id; s.Me.Role = Role.Lecturer;
        var meetingId = await s.Tracking.CreateMeetingAsync(new MeetingRequest(internshipId, new DateTime(2027, 3, 1, 8, 0, 0, DateTimeKind.Utc), "Google Meet", "Rà soát báo cáo", null), default);
        await s.Tracking.UpdateMeetingAsync(meetingId, new UpdateMeetingRequest(null, null, null, "SV đủ điều kiện viết báo cáo cuối"), default);

        // Tuần 9 (02/03/2027): SV nộp FinalReport hợp lệ (8/10 = 80% log + đề cương Approved)
        s.Clock.SetUtcNow(new DateTimeOffset(2027, 3, 2, 10, 0, 0, TimeSpan.Zero));
        s.Me.UserId = uSv.Id; s.Me.Role = Role.Student;
        var reportAttachment = await UploadSampleAsync(s.Files, "baocao_cuoi.pdf", "report");
        var finalRep = await s.Tracking.SubmitReportAsync(new ReportRequest(internshipId, ReportType.FinalReport, reportAttachment), default);
        Assert.Equal(ReportType.FinalReport, finalRep.Type);

        // Trong cửa sổ 7 ngày cuối kỳ (10/03/2027): NTD chấm trước điểm doanh nghiệp
        s.Clock.SetUtcNow(new DateTimeOffset(2027, 3, 10, 10, 0, 0, TimeSpan.Zero));
        s.Me.UserId = uHrMentor.Id; s.Me.Role = Role.CompanyMember;
        await s.Evaluations.SaveAsync(new EvaluationRequest(
            internshipId,
            EvaluatorRole.Company,
            EvaluationService.TemplateFor(EvaluatorRole.Company).Select(t => new CriterionInput(t.Name, 9.0m)).ToList(),
            "Thái độ xuất sắc",
            true,
            null), default);

        // Qua ReportDeadline (21/03/2027): Active -> Grading, SV đánh giá DN 5 sao
        s.Clock.SetUtcNow(new DateTimeOffset(2027, 3, 21, 9, 0, 0, TimeSpan.Zero));
        s.Me.UserId = uSv.Id; s.Me.Role = Role.Student;
        Assert.Equal(InternshipStatus.Grading, (await s.Internships.GetAsync(internshipId, default)).Status);
        await s.Tracking.SubmitFeedbackAsync(internshipId, new FeedbackRequest(5, "Môi trường rất chuyên nghiệp"), default);

        // ---- TV5: GVHD & GVPB chấm -> Giáo vụ chốt & công bố điểm ----
        s.Me.UserId = uGvhd.Id; s.Me.Role = Role.Lecturer;
        await s.Evaluations.SaveAsync(new EvaluationRequest(
            internshipId,
            EvaluatorRole.LecturerReport,
            EvaluationService.TemplateFor(EvaluatorRole.LecturerReport).Select(t => new CriterionInput(t.Name, 8.5m)).ToList(),
            "Báo cáo rõ ràng",
            true,
            null), default);

        s.Me.UserId = uGvpb.Id; s.Me.Role = Role.Lecturer;
        await s.Evaluations.SaveAsync(new EvaluationRequest(
            internshipId,
            EvaluatorRole.Reviewer,
            EvaluationService.TemplateFor(EvaluatorRole.Reviewer).Select(t => new CriterionInput(t.Name, 8.0m)).ToList(),
            "Trả lời phản biện tốt",
            true,
            null), default);

        s.Me.UserId = admin.Id; s.Me.Role = Role.Admin;
        var finalized = await s.Evaluations.FinalizeAsync(internshipId, default);
        Assert.True(finalized.Passed);
        // 0.3 * 9.0 + 0.3 * 8.5 + 0.4 * 8.0 = 2.7 + 2.55 + 3.2 = 8.45 -> half-up 1 chữ số = 8.5
        Assert.Equal(8.5m, finalized.FinalScore);
        await s.Evaluations.PublishOneAsync(internshipId, default);

        s.Me.UserId = uSv.Id; s.Me.Role = Role.Student;
        Assert.Equal(8.5m, (await s.Internships.GetAsync(internshipId, default)).FinalScore);

        // ---- TV1: Cấp chứng nhận số & xác minh công khai ----
        s.Me.UserId = admin.Id; s.Me.Role = Role.Admin;
        var certDto = await s.Blockchain.IssueCertificateAsync(internshipId, default);
        Assert.Equal(1, await s.Blockchain.ProcessQueueAsync(default));
        var verify = await s.Blockchain.VerifyAsync(new VerifyRequest(certDto.RecordId, certDto.DataHash), default);
        Assert.Equal(VerificationOutcome.Valid, verify.Outcome);
    }

    [Fact]
    public async Task Offer_rejected_reopens_quota_and_two_level_change_request_preserves_logs()
    {
        var s = CreateSuite(new DateTimeOffset(2026, 12, 8, 8, 0, 0, TimeSpan.Zero));
        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin", FullName = "Giáo vụ", Role = Role.Admin };
        s.Db.Users.Add(admin);
        var (uSv1, sv1) = TestDb.AddStudent(s.Db, "sv_e2e_1", credits: 80, passedTtcs: false);
        var (uSv2, sv2) = TestDb.AddStudent(s.Db, "sv_e2e_2", credits: 80, passedTtcs: false);
        sv1.CvShareConsent = sv2.CvShareConsent = true;
        sv1.CvUrl = "/api/files/cv1"; sv2.CvUrl = "/api/files/cv2";
        var (uGv, _) = TestDb.AddLecturer(s.Db, "GV_E2E");
        var (company, uHr, _) = TestDb.AddCompany(s.Db, "VNPT Đồng Tháp", "1400123456");

        var period = TestDb.AddPeriod(s.Db, InternshipType.Ttcs);
        period.RegisterStart = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        period.RegisterEnd = new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc);
        period.StartDate = new DateTime(2026, 12, 21, 0, 0, 0, DateTimeKind.Utc);
        period.EndDate = new DateTime(2027, 2, 1, 0, 0, 0, DateTimeKind.Utc);
        period.ReportDeadline = new DateTime(2027, 2, 6, 0, 0, 0, DateTimeKind.Utc);
        var post = TestDb.AddJobPost(s.Db, period, company, quota: 1, acceptedCount: 0, status: JobPostStatus.Open,
            deadline: new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Utc));
        await s.Db.SaveChangesAsync();

        // SV1 chiếm suất duy nhất
        s.Me.UserId = uSv1.Id; s.Me.Role = Role.Student;
        var a1 = await s.Applications.ApplyAsync(new ApplyRequest(post.Id, null, null), default);
        s.Me.UserId = uHr.Id; s.Me.Role = Role.CompanyMember;
        await s.Applications.DecideAsync(a1.Id, new ApplicationDecisionRequest(ApplicationStatus.UnderReview, null, null, null, null), default);
        await s.Applications.DecideAsync(a1.Id, OfferRequest(uHr.Id, period), default);
        s.Me.UserId = uSv1.Id; s.Me.Role = Role.Student;
        var i1 = await s.Applications.AcceptOfferAsync(a1.Id, default);
        Assert.Equal(JobPostStatus.QuotaReached, post.Status);

        // Giáo vụ từ chối SV1 -> BR-22 mở lại tin Open cho SV2 ứng tuyển
        s.Me.UserId = admin.Id; s.Me.Role = Role.Admin;
        await s.Internships.RejectAsync(i1, new ReviewRequest("Hồ sơ không đạt", null), needsRevision: false, default);
        Assert.Equal(JobPostStatus.Open, post.Status);
        Assert.Equal(0, post.AcceptedCount);

        // SV2 ứng tuyển, nhận Offer, được duyệt & phân công GVHD
        s.Me.UserId = uSv2.Id; s.Me.Role = Role.Student;
        var a2 = await s.Applications.ApplyAsync(new ApplyRequest(post.Id, null, null), default);
        s.Me.UserId = uHr.Id; s.Me.Role = Role.CompanyMember;
        await s.Applications.DecideAsync(a2.Id, new ApplicationDecisionRequest(ApplicationStatus.UnderReview, null, null, null, null), default);
        await s.Applications.DecideAsync(a2.Id, OfferRequest(uHr.Id, period), default);
        s.Me.UserId = uSv2.Id; s.Me.Role = Role.Student;
        var i2 = await s.Applications.AcceptOfferAsync(a2.Id, default);

        s.Me.UserId = admin.Id; s.Me.Role = Role.Admin;
        await s.Internships.ApproveAsync(i2, new ReviewRequest("Duyệt", null), default);
        await s.Internships.AssignAsync(i2, new AssignRequest(uGv.Id, null), default);

        // SV2 bắt đầu thực tập và nộp nhật ký tuần 1
        s.Clock.SetUtcNow(new DateTimeOffset(2026, 12, 23, 9, 0, 0, TimeSpan.Zero));
        s.Me.UserId = uSv2.Id; s.Me.Role = Role.Student;
        Assert.Equal(InternshipStatus.Active, (await s.Internships.GetAsync(i2, default)).Status);
        await s.Tracking.SubmitLogAsync(i2, new WeeklyLogRequest(1, "Làm quen hệ thống", "Tốt", null, null, null), default);

        // SV2 đổi nơi trong tuần 1 (BR-13) -> GVHD duyệt cấp 1 -> Giáo vụ duyệt cấp 2
        var cr = await s.Internships.CreateChangeRequestAsync(i2, new CreateChangeRequest(
            ChangeRequestType.ChangeCompany, "Chuyển sang chi nhánh gần trường",
            "Công ty Mekong Tech", "1400999888", "TP. Cao Lãnh"), default);

        s.Me.UserId = uGv.Id; s.Me.Role = Role.Lecturer;
        await s.Internships.DecideChangeRequestAsync(cr.Id, new ChangeDecisionRequest(true, "GVHD nhất trí"), default);

        s.Me.UserId = admin.Id; s.Me.Role = Role.Admin;
        await s.Internships.DecideChangeRequestAsync(cr.Id, new ChangeDecisionRequest(true, "Giáo vụ duyệt"), default);

        var finalI2 = await s.Internships.GetAsync(i2, default);
        Assert.Equal("Công ty Mekong Tech", finalI2.CompanyName);
        Assert.Single(await s.Tracking.ListLogsAsync(i2, default));
    }

    private static ApplicationDecisionRequest OfferRequest(Guid mentorId, InternshipPeriod period) =>
        new(ApplicationStatus.Offered, null, null, null, null, "Backend Intern", mentorId, period.StartDate, period.EndDate);
}
