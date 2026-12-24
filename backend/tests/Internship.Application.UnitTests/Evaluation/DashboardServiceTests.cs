using System.Text.Json;
using Internship.Application.Services;
using Internship.Domain.Entities;
using Internship.Domain.Enums;

namespace Internship.Application.UnitTests.Evaluation;

/// <summary>Unit Test cho DashboardService thuộc TV5: thống kê Admin, Giảng viên và Sinh viên (bao gồm bảo mật BR-16).</summary>
public class DashboardServiceTests
{
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task AdminAsync_computes_accurate_stats_by_period_and_handles_zero_students()
    {
        var db = TestDb.Create();
        var me = new FakeCurrentUser();
        var clock = new FakeTimeProvider(new DateTimeOffset(2027, 3, 21, 9, 0, 0, TimeSpan.Zero));
        var notifier = new Notifier(db, me);
        var files = new FileService(db, me, new MemoryStorage(), TestDb.CreateInternshipService(db, me));
        var periods = new PeriodService(db, notifier, clock, me);
        var internships = new InternshipService(db, me, notifier, periods, clock);
        var tracking = new TrackingService(db, me, notifier, internships, files, clock);
        var dashboard = new DashboardService(db, me, notifier, tracking);

        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin", FullName = "Giáo vụ", Role = Role.Admin };
        db.Users.Add(admin);
        await db.SaveChangesAsync();

        me.UserId = admin.Id;
        me.Role = Role.Admin;

        // Trường hợp 0 sinh viên -> không chia cho 0
        var emptyStats = await dashboard.AdminAsync(null, default);
        Assert.Equal(0, emptyStats.Students);
        Assert.Equal(0, emptyStats.PlacedRate);
        Assert.Equal(0, emptyStats.PassRate);

        // Bổ sung dữ liệu thật 2 đợt
        var (_, sv1) = TestDb.AddStudent(db, "SV_D1");
        var (_, sv2) = TestDb.AddStudent(db, "SV_D2");
        var (_, sv3) = TestDb.AddStudent(db, "SV_D3");
        var (coVerified, _, _) = TestDb.AddCompany(db, "FPT Software", "0101112223", CompanyVerifyStatus.Verified);
        TestDb.AddCompany(db, "Pending Corp", "0104445556", CompanyVerifyStatus.Pending);

        var p1 = TestDb.AddPeriod(db, InternshipType.Tttn);
        var p2 = TestDb.AddPeriod(db, InternshipType.Ttcs);
        TestDb.AddJobPost(db, p1, coVerified, quota: 5, status: JobPostStatus.Open);
        TestDb.AddJobPost(db, p1, coVerified, quota: 2, status: JobPostStatus.PendingApproval);

        var i1 = TestDb.AddInternship(db, p1, sv1, InternshipStatus.Passed, published: true, locked: true, score: 8.8m);
        i1.CompanyScore = 9.0m;
        var i2 = TestDb.AddInternship(db, p1, sv2, InternshipStatus.Failed, published: false, locked: true, score: 4.5m);
        i2.CompanyScore = 4.0m;
        var i3 = TestDb.AddInternship(db, p1, sv3, InternshipStatus.Grading, published: false, locked: false, score: null);
        i3.CompanyScore = null; // Thiếu phiếu DN (BR-28)
        await db.SaveChangesAsync();

        var statsP1 = await dashboard.AdminAsync(p1.Id, default);
        Assert.Equal(3, statsP1.Students);
        Assert.Equal(3, statsP1.Registered);
        Assert.Equal(3, statsP1.Placed);
        Assert.Equal(100.0, statsP1.PlacedRate);
        Assert.Equal(1, statsP1.VerifiedCompanies);
        Assert.Equal(1, statsP1.PendingCompanies);
        Assert.Equal(1, statsP1.OpenJobPosts);
        Assert.Equal(1, statsP1.PendingJobPosts);
        Assert.Equal(1, statsP1.PassedCount);
        Assert.Equal(1, statsP1.FailedCount);
        Assert.Equal(50.0, statsP1.PassRate);
        Assert.Equal(2, statsP1.FinalizedCount);
        Assert.Equal(1, statsP1.PublishedCount);
        Assert.Equal(1, statsP1.MissingCompanyEvaluations);
        Assert.Equal(1, statsP1.ScoreDistribution.Single(b => b.Key == "<5").Count);
        Assert.Equal(1, statsP1.ScoreDistribution.Single(b => b.Key == "8.5-10").Count);

        // Đợt p2 không có hồ sơ nào
        var statsP2 = await dashboard.AdminAsync(p2.Id, default);
        Assert.Equal(0, statsP2.Registered);
        Assert.Equal(0, statsP2.MissingCompanyEvaluations);
    }

    [Fact]
    public async Task LecturerAsync_counts_supervised_reviewed_pending_items_and_toGrade()
    {
        var db = TestDb.Create();
        var me = new FakeCurrentUser();
        var clock = new FakeTimeProvider(new DateTimeOffset(2027, 2, 10, 9, 0, 0, TimeSpan.Zero));
        var notifier = new Notifier(db, me);
        var files = new FileService(db, me, new MemoryStorage(), TestDb.CreateInternshipService(db, me));
        var periods = new PeriodService(db, notifier, clock, me);
        var internships = new InternshipService(db, me, notifier, periods, clock);
        var tracking = new TrackingService(db, me, notifier, internships, files, clock);
        var dashboard = new DashboardService(db, me, notifier, tracking);

        var (uGv, _) = TestDb.AddLecturer(db, "GV_DASH");
        var (uGvOther, _) = TestDb.AddLecturer(db, "GV_OTHER");
        var (_, sv1) = TestDb.AddStudent(db, "SV_L1");
        var (_, sv2) = TestDb.AddStudent(db, "SV_L2");
        var p = TestDb.AddPeriod(db, InternshipType.Tttn);

        var i1 = TestDb.AddInternship(db, p, sv1, InternshipStatus.Grading);
        i1.LecturerId = uGv.Id;
        var i2 = TestDb.AddInternship(db, p, sv2, InternshipStatus.Grading);
        i2.LecturerId = uGvOther.Id;
        i2.ReviewerId = uGv.Id;

        db.WeeklyLogs.Add(new WeeklyLog { InternshipId = i1.Id, WeekNo = 1, TasksDone = "A", Results = "B" });
        db.Reports.Add(new ReportSubmission
        {
            InternshipId = i1.Id, Type = ReportType.Proposal, FileUrl = "/f", FileName = "p.pdf",
            FileSizeBytes = 100, FileSha256 = new string('a', 64), Status = ReportStatus.Submitted
        });
        await db.SaveChangesAsync();

        me.UserId = uGv.Id;
        me.Role = Role.Lecturer;
        var json = JsonSerializer.SerializeToElement(await dashboard.LecturerAsync(default), WebJson);

        Assert.Equal(1, json.GetProperty("students").GetInt32());
        Assert.Equal(1, json.GetProperty("reviewStudents").GetInt32());
        Assert.Equal(1, json.GetProperty("pendingLogs").GetInt32());
        Assert.Equal(1, json.GetProperty("pendingProposals").GetInt32());
        Assert.Equal(1, json.GetProperty("toGrade").GetInt32());
        Assert.Equal(1, json.GetProperty("toReview").GetInt32());
    }

    [Fact]
    public async Task StudentAsync_masks_final_score_before_publish_BR16_and_exposes_after_publish()
    {
        var db = TestDb.Create();
        var me = new FakeCurrentUser();
        var clock = new FakeTimeProvider(new DateTimeOffset(2027, 3, 21, 9, 0, 0, TimeSpan.Zero));
        var notifier = new Notifier(db, me);
        var files = new FileService(db, me, new MemoryStorage(), TestDb.CreateInternshipService(db, me));
        var periods = new PeriodService(db, notifier, clock, me);
        var internships = new InternshipService(db, me, notifier, periods, clock);
        var tracking = new TrackingService(db, me, notifier, internships, files, clock);
        var dashboard = new DashboardService(db, me, notifier, tracking);

        var (uSv, sv) = TestDb.AddStudent(db, "SV_DASH");
        var p = TestDb.AddPeriod(db, InternshipType.Tttn);
        var intern = TestDb.AddInternship(db, p, sv, InternshipStatus.Passed, published: false, locked: true, score: 8.7m);
        db.Reports.Add(new ReportSubmission
        {
            InternshipId = intern.Id, Type = ReportType.FinalReport, FileUrl = "/f", FileName = "final.pdf",
            FileSizeBytes = 200, FileSha256 = new string('b', 64), Status = ReportStatus.Submitted
        });
        notifier.Notify(uSv.Id, "Nhắc nhở", "Nội dung", "General");
        await db.SaveChangesAsync();

        me.UserId = uSv.Id;
        me.Role = Role.Student;

        var beforePublish = JsonSerializer.SerializeToElement(await dashboard.StudentAsync(default), WebJson);
        Assert.Equal(1, beforePublish.GetProperty("unreadNotifications").GetInt32());
        Assert.Equal(1, beforePublish.GetProperty("reportsCount").GetInt32());
        Assert.True(beforePublish.GetProperty("finalReportSubmitted").GetBoolean());
        Assert.Equal(JsonValueKind.Null, beforePublish.GetProperty("current").GetProperty("finalScore").ValueKind);

        intern.IsScorePublished = true;
        await db.SaveChangesAsync();

        var afterPublish = JsonSerializer.SerializeToElement(await dashboard.StudentAsync(default), WebJson);
        Assert.Equal(8.7m, afterPublish.GetProperty("current").GetProperty("finalScore").GetDecimal());
    }
}
