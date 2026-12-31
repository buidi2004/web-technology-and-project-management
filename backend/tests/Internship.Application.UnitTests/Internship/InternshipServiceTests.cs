using Internship.Application.Services;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Internship.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.UnitTests.Workflow;

/// <summary>TDD kiểm thử nghiệp vụ Thành viên 4 — InternshipService (BR-01..BR-03, BR-09, BR-10, BR-13, BR-16, BR-22, BR-26).</summary>
public class InternshipServiceTests
{
    private sealed record Ctx(AppDbContext Db, FakeCurrentUser Me, FakeTimeProvider Clock, PeriodService Periods, InternshipService Svc);

    private static Ctx CreateCtx(DateTimeOffset? now = null)
    {
        var db = TestDb.Create();
        var me = new FakeCurrentUser();
        var clock = new FakeTimeProvider(now ?? new DateTimeOffset(2026, 12, 10, 8, 0, 0, TimeSpan.Zero));
        var notifier = new Notifier(db, me);
        var periods = new PeriodService(db, notifier, clock, me);
        var svc = new InternshipService(db, me, notifier, periods, clock);
        return new Ctx(db, me, clock, periods, svc);
    }

    private static InternshipPeriod AddOpenPeriod(AppDbContext db, FakeTimeProvider clock, InternshipType type = InternshipType.Tttn)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var days = type == InternshipType.Ttcs ? 49 : 84; // 7 tuần cho TTCS, 12 tuần cho TTTN
        var p = new InternshipPeriod
        {
            Name = type == InternshipType.Ttcs ? "TTCS HK1" : "TTTN HK1",
            Type = type,
            Status = PeriodStatus.Open,
            RegisterStart = now.AddDays(-5),
            RegisterEnd = now.AddDays(10),
            StartDate = now.AddDays(12),
            EndDate = now.AddDays(12 + days),
            ReportDeadline = now.AddDays(12 + days + 5),
            GradingDeadline = now.AddDays(12 + days + 12)
        };
        db.Periods.Add(p);
        return p;
    }

    private static InternshipRequest ValidSelfFound(Guid periodId, bool submit = true) => new(
        periodId, InternshipSource.SelfFound, "Công ty ABC", "0101234567",
        "123 Phạm Hữu Lầu, TP. Cao Lãnh", "Backend Intern", "Nguyễn Văn Mentor",
        "mentor@abc.vn", "0909123456", null, null, "/api/files/acceptance-1", submit);

    [Fact]
    public async Task Student_cannot_register_twice_in_same_period_unless_rejected_or_cancelled_BR01()
    {
        var c = CreateCtx();
        var (u, _) = TestDb.AddStudent(c.Db, "sv001");
        var period = AddOpenPeriod(c.Db, c.Clock);
        await c.Db.SaveChangesAsync();

        c.Me.UserId = u.Id;
        c.Me.Role = Role.Student;

        var first = await c.Svc.SaveAsync(null, ValidSelfFound(period.Id, submit: true), default);
        Assert.Equal(InternshipStatus.Pending, first.Status);

        await Assert.ThrowsAsync<ConflictException>(() =>
            c.Svc.SaveAsync(null, ValidSelfFound(period.Id, submit: true), default));

        // Khi Giáo vụ từ chối, SV được phép đăng ký lại trong cùng đợt
        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin", FullName = "Giáo vụ", Role = Role.Admin };
        c.Db.Users.Add(admin);
        await c.Db.SaveChangesAsync();
        c.Me.UserId = admin.Id;
        c.Me.Role = Role.Admin;
        await c.Svc.RejectAsync(first.Id, new ReviewRequest("Thiếu mộc đỏ", null), needsRevision: false, default);

        c.Me.UserId = u.Id;
        c.Me.Role = Role.Student;
        var second = await c.Svc.SaveAsync(null, ValidSelfFound(period.Id, submit: true), default);
        Assert.Equal(InternshipStatus.Pending, second.Status);
    }

    [Fact]
    public async Task Credit_and_ttcs_prerequisite_block_submit_unless_admin_grants_exception_BR02_BR03()
    {
        var c = CreateCtx();
        var (u, _) = TestDb.AddStudent(c.Db, "sv002", credits: 95, passedTtcs: false);
        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin", FullName = "Giáo vụ", Role = Role.Admin };
        c.Db.Users.Add(admin);
        var period = AddOpenPeriod(c.Db, c.Clock, InternshipType.Tttn);
        await c.Db.SaveChangesAsync();

        c.Me.UserId = u.Id;
        c.Me.Role = Role.Student;

        await Assert.ThrowsAsync<BadRequestException>(() =>
            c.Svc.SaveAsync(null, ValidSelfFound(period.Id, submit: true), default));

        // Chặn tạo SystemOffer thủ công từ phía SV (BR-03)
        await Assert.ThrowsAsync<BadRequestException>(() =>
            c.Svc.SaveAsync(null, ValidSelfFound(period.Id, submit: false) with { Source = InternshipSource.SystemOffer }, default));

        // Giáo vụ duyệt ngoại lệ cho hồ sơ Pending với ExceptionReason (BR-02)
        var savedDraft = await c.Svc.SaveAsync(null, ValidSelfFound(period.Id, submit: false), default);
        var entity = await c.Db.Internships.FirstAsync(x => x.Id == savedDraft.Id);
        entity.Status = InternshipStatus.Pending;
        await c.Db.SaveChangesAsync();

        c.Me.UserId = admin.Id;
        c.Me.Role = Role.Admin;
        await Assert.ThrowsAsync<BadRequestException>(() => c.Svc.ApproveAsync(savedDraft.Id, new ReviewRequest(null, null), default));

        var approved = await c.Svc.ApproveAsync(savedDraft.Id, new ReviewRequest("Đồng ý ngoại lệ", "SV bảo lưu đợt trước"), default);
        Assert.Equal(InternshipStatus.Approved, approved.Status);
        Assert.Contains(await c.Db.AuditLogs.ToListAsync(), a => a.Action == "EligibilityException" && a.EntityId == savedDraft.Id.ToString());
    }

    [Fact]
    public async Task Form_validation_enforces_tax_code_mentor_email_acceptance_letter_and_faculty_assigned()
    {
        var c = CreateCtx();
        var (u, _) = TestDb.AddStudent(c.Db, "sv003");
        var period = AddOpenPeriod(c.Db, c.Clock, InternshipType.Ttcs);
        await c.Db.SaveChangesAsync();

        c.Me.UserId = u.Id;
        c.Me.Role = Role.Student;

        // Sai MST
        await Assert.ThrowsAsync<BadRequestException>(() =>
            c.Svc.SaveAsync(null, ValidSelfFound(period.Id) with { CompanyTaxCode = "123" }, default));
        // Email mentor trùng email SV
        await Assert.ThrowsAsync<BadRequestException>(() =>
            c.Svc.SaveAsync(null, ValidSelfFound(period.Id) with { MentorEmail = u.Email }, default));
        // Thiếu giấy tiếp nhận
        await Assert.ThrowsAsync<BadRequestException>(() =>
            c.Svc.SaveAsync(null, ValidSelfFound(period.Id) with { AcceptanceLetterUrl = null }, default));
        // Thời lượng dưới mức tối thiểu TTCS (6 tuần)
        await Assert.ThrowsAsync<BadRequestException>(() =>
            c.Svc.SaveAsync(null, ValidSelfFound(period.Id) with { StartDate = period.StartDate, EndDate = period.StartDate.AddDays(14) }, default));

        // Đề nghị Khoa phân công không cần nhập công ty
        var fa = await c.Svc.SaveAsync(null, new InternshipRequest(period.Id, InternshipSource.FacultyAssigned,
            null, null, null, null, null, null, null, null, null, null, Submit: true), default);
        Assert.Equal(InternshipSource.FacultyAssigned, fa.Source);
        Assert.Equal(InternshipStatus.Pending, fa.Status);
    }

    [Fact]
    public async Task Rejecting_and_cancelling_offer_internship_restores_job_quota_only_when_not_expired_BR22()
    {
        var c = CreateCtx();
        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin", FullName = "Giáo vụ", Role = Role.Admin };
        c.Db.Users.Add(admin);
        var (_, s1) = TestDb.AddStudent(c.Db, "sv_offer1");
        var (_, s2) = TestDb.AddStudent(c.Db, "sv_offer2");
        var period = AddOpenPeriod(c.Db, c.Clock);
        var (company, _, _) = TestDb.AddCompany(c.Db);

        var openPost = TestDb.AddJobPost(c.Db, period, company, quota: 1, acceptedCount: 1, status: JobPostStatus.QuotaReached,
            deadline: c.Clock.GetUtcNow().UtcDateTime.AddDays(5));
        var app1 = TestDb.AddOfferApplication(c.Db, openPost, s1);
        var i1 = TestDb.AddInternship(c.Db, period, s1, InternshipStatus.Pending);
        i1.Source = InternshipSource.SystemOffer;
        i1.CompanyId = company.Id;
        i1.ApplicationId = app1.Id;

        var expiredPost = TestDb.AddJobPost(c.Db, period, company, quota: 1, acceptedCount: 1, status: JobPostStatus.QuotaReached,
            deadline: c.Clock.GetUtcNow().UtcDateTime.AddDays(-1));
        var app2 = TestDb.AddOfferApplication(c.Db, expiredPost, s2);
        var i2 = TestDb.AddInternship(c.Db, period, s2, InternshipStatus.Pending);
        i2.Source = InternshipSource.SystemOffer;
        i2.CompanyId = company.Id;
        i2.ApplicationId = app2.Id;
        await c.Db.SaveChangesAsync();

        c.Me.UserId = admin.Id;
        c.Me.Role = Role.Admin;

        // Từ chối hồ sơ từ Offer còn hạn -> phải hoàn AcceptedCount về 0 và mở lại Open (BR-22)
        await c.Svc.RejectAsync(i1.Id, new ReviewRequest("Không phù hợp chuyên ngành", null), needsRevision: false, default);
        Assert.Equal(0, openPost.AcceptedCount);
        Assert.Equal(JobPostStatus.Open, openPost.Status);

        // Từ chối/Hủy hồ sơ từ Offer đã quá hạn -> giảm AcceptedCount về 0 nhưng KHÔNG mở lại Open
        await c.Svc.CancelAsync(i2.Id, "Tin đã hết hạn tuyển", default);
        Assert.Equal(0, expiredPost.AcceptedCount);
        Assert.NotEqual(JobPostStatus.Open, expiredPost.Status);
    }

    [Fact]
    public async Task Assign_enforces_lecturer_limit_distinct_reviewer_reviewer_limit_and_auto_assign_BR09_BR10_BR26()
    {
        var c = CreateCtx();
        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin", FullName = "Giáo vụ", Role = Role.Admin };
        c.Db.Users.Add(admin);
        var period = AddOpenPeriod(c.Db, c.Clock);
        var (uGv1, gv1) = TestDb.AddLecturer(c.Db, "gv001", specialization: "CNTT", maxStudents: 1);
        var (uGv2, gv2) = TestDb.AddLecturer(c.Db, "gv002", specialization: "Kinh tế", maxStudents: 20);
        var (uRev, _) = TestDb.AddLecturer(c.Db, "gv_rev", specialization: "CNTT", maxStudents: 20);

        var (_, sv1) = TestDb.AddStudent(c.Db, "sv_a1");
        var (_, sv2) = TestDb.AddStudent(c.Db, "sv_a2");
        var i1 = TestDb.AddInternship(c.Db, period, sv1, InternshipStatus.Approved);
        var i2 = TestDb.AddInternship(c.Db, period, sv2, InternshipStatus.Approved);
        await c.Db.SaveChangesAsync();

        c.Me.UserId = admin.Id;
        c.Me.Role = Role.Admin;

        // BR-10: GVPB phải khác GVHD
        await Assert.ThrowsAsync<BadRequestException>(() =>
            c.Svc.AssignAsync(i1.Id, new AssignRequest(uGv1.Id, uGv1.Id), default));

        await c.Svc.AssignAsync(i1.Id, new AssignRequest(uGv1.Id, uRev.Id), default);

        // BR-09: gv1 chỉ nhận tối đa 1 SV
        await Assert.ThrowsAsync<ConflictException>(() =>
            c.Svc.AssignAsync(i2.Id, new AssignRequest(uGv1.Id, null), default));

        // BR-26: Mặc định trần GVPB tối đa 15 SV/đợt -> gán thêm 14 SV nữa đạt 15, SV thứ 16 phải bị chặn
        for (int idx = 0; idx < 14; idx++)
        {
            var (_, svExtra) = TestDb.AddStudent(c.Db, $"sv_rev_{idx}");
            var extra = TestDb.AddInternship(c.Db, period, svExtra, InternshipStatus.Approved);
            extra.LecturerId = uGv2.Id;
            extra.ReviewerId = uRev.Id;
        }
        await c.Db.SaveChangesAsync();

        await Assert.ThrowsAsync<ConflictException>(() =>
            c.Svc.AssignAsync(i2.Id, new AssignRequest(uGv2.Id, uRev.Id), default));

        // AutoAssignAsync ưu tiên GV còn tải, khớp chuyên môn (CNTT -> uRev 0 SV thay vì gv2 Kinh tế 14 SV)
        var (_, sv3) = TestDb.AddStudent(c.Db, "sv_auto");
        var i3 = TestDb.AddInternship(c.Db, period, sv3, InternshipStatus.Approved);
        await c.Db.SaveChangesAsync();

        var autoRes = await c.Svc.AutoAssignAsync(period.Id, default);
        Assert.True(autoRes.Assigned >= 1);
        Assert.Equal(uRev.Id, (await c.Db.Internships.AsNoTracking().FirstAsync(x => x.Id == i3.Id)).LecturerId);
    }

    [Fact]
    public async Task Change_request_follows_two_level_approval_updates_company_and_keeps_logs_BR13()
    {
        var c = CreateCtx(new DateTimeOffset(2026, 12, 10, 8, 0, 0, TimeSpan.Zero));
        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin", FullName = "Giáo vụ", Role = Role.Admin };
        c.Db.Users.Add(admin);
        var (uSv, sv) = TestDb.AddStudent(c.Db, "sv_cr");
        var (uGv, _) = TestDb.AddLecturer(c.Db, "gv_cr");
        var period = AddOpenPeriod(c.Db, c.Clock);
        period.StartDate = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        period.EndDate = new DateTime(2027, 2, 23, 0, 0, 0, DateTimeKind.Utc);
        var i = TestDb.AddInternship(c.Db, period, sv, InternshipStatus.Active);
        i.LecturerId = uGv.Id;
        c.Db.WeeklyLogs.Add(new WeeklyLog { InternshipId = i.Id, WeekNo = 1, TasksDone = "Onboarding", Results = "OK" });
        await c.Db.SaveChangesAsync();

        // Trong 2 tuần đầu (ngày 10/12 sau StartDate 01/12) -> SV tạo yêu cầu đổi nơi
        c.Me.UserId = uSv.Id;
        c.Me.Role = Role.Student;
        var cr = await c.Svc.CreateChangeRequestAsync(i.Id, new CreateChangeRequest(
            ChangeRequestType.ChangeCompany, "Đơn vị cũ giải thể chi nhánh",
            "Công ty Tân Tiến", "0312345678", "99 Nguyễn Huệ, Cao Lãnh"), default);
        Assert.Equal(ChangeRequestStatus.Pending, cr.Status);

        // Chặn tạo trùng yêu cầu Pending
        await Assert.ThrowsAsync<ConflictException>(() =>
            c.Svc.CreateChangeRequestAsync(i.Id, new CreateChangeRequest(ChangeRequestType.CancelInternship, "Xin hủy", null, null, null), default));

        // Giáo vụ chưa được duyệt khi GVHD chưa duyệt (BR-13)
        c.Me.UserId = admin.Id;
        c.Me.Role = Role.Admin;
        await Assert.ThrowsAsync<ConflictException>(() =>
            c.Svc.DecideChangeRequestAsync(cr.Id, new ChangeDecisionRequest(true, "Admin duyệt sớm"), default));

        // GVHD duyệt cấp 1 -> LecturerApproved
        c.Me.UserId = uGv.Id;
        c.Me.Role = Role.Lecturer;
        await c.Svc.DecideChangeRequestAsync(cr.Id, new ChangeDecisionRequest(true, "GVHD đồng ý"), default);
        Assert.Equal(ChangeRequestStatus.LecturerApproved, (await c.Db.ChangeRequests.FirstAsync(x => x.Id == cr.Id)).Status);

        // Giáo vụ duyệt cấp 2 -> cập nhật công ty mới & giữ nguyên nhật ký tuần cũ
        c.Me.UserId = admin.Id;
        c.Me.Role = Role.Admin;
        await c.Svc.DecideChangeRequestAsync(cr.Id, new ChangeDecisionRequest(true, "Giáo vụ chấp thuận"), default);

        var updated = await c.Db.Internships.Include(x => x.WeeklyLogs).FirstAsync(x => x.Id == i.Id);
        Assert.Equal("Công ty Tân Tiến", updated.CompanyName);
        Assert.Equal("0312345678", updated.CompanyTaxCode);
        Assert.Equal("99 Nguyễn Huệ, Cao Lãnh", updated.WorkAddress);
        Assert.Single(updated.WeeklyLogs);

        // Sau 2 tuần đầu -> chặn SV tự gửi ChangeCompany
        c.Clock.SetUtcNow(new DateTimeOffset(2026, 12, 20, 8, 0, 0, TimeSpan.Zero));
        c.Me.UserId = uSv.Id;
        c.Me.Role = Role.Student;
        await Assert.ThrowsAsync<ConflictException>(() =>
            c.Svc.CreateChangeRequestAsync(i.Id, new CreateChangeRequest(ChangeRequestType.ChangeCompany, "Đổi trễ", "Cty B", "0109998887", "Q1"), default));
    }

    [Fact]
    public async Task RefreshStatuses_transitions_lifecycle_and_masks_scores_by_role()
    {
        var clockStart = new DateTimeOffset(2026, 12, 10, 8, 0, 0, TimeSpan.Zero);
        var c = CreateCtx(clockStart);
        var (uSv, sv) = TestDb.AddStudent(c.Db, "sv_life");
        var (uOtherSv, _) = TestDb.AddStudent(c.Db, "sv_other");
        var (uGv, _) = TestDb.AddLecturer(c.Db, "gv_life");
        var (company, uMentor, _) = TestDb.AddCompany(c.Db);

        var period = AddOpenPeriod(c.Db, c.Clock);
        period.StartDate = new DateTime(2026, 12, 12, 0, 0, 0, DateTimeKind.Utc);
        period.EndDate = new DateTime(2027, 3, 6, 0, 0, 0, DateTimeKind.Utc);
        period.ReportDeadline = new DateTime(2027, 3, 10, 0, 0, 0, DateTimeKind.Utc);

        var i = TestDb.AddInternship(c.Db, period, sv, InternshipStatus.Approved);
        i.LecturerId = uGv.Id;
        i.CompanyId = company.Id;
        i.CompanyScore = 8.5m;
        i.ReportScore = 9.0m;
        i.FinalScore = 8.7m;
        i.IsScorePublished = false;
        await c.Db.SaveChangesAsync();

        // NTD gán Mentor
        c.Me.UserId = uMentor.Id;
        c.Me.Role = Role.CompanyMember;
        await c.Svc.AssignMentorAsync(i.Id, uMentor.Id, default);
        Assert.Equal(uMentor.Id, (await c.Db.Internships.FirstAsync(x => x.Id == i.Id)).MentorUserId);

        // Chặn SV khác xem hồ sơ (RBAC theo bản ghi)
        c.Me.UserId = uOtherSv.Id;
        c.Me.Role = Role.Student;
        await Assert.ThrowsAsync<ForbiddenException>(() => c.Svc.GetAsync(i.Id, default));

        // Đến StartDate -> Approved tự động chuyển Active; trước khi publish thì SV bị ẩn điểm
        c.Clock.SetUtcNow(new DateTimeOffset(2026, 12, 13, 8, 0, 0, TimeSpan.Zero));
        c.Me.UserId = uSv.Id;
        c.Me.Role = Role.Student;
        var activeDto = await c.Svc.GetAsync(i.Id, default);
        Assert.Equal(InternshipStatus.Active, activeDto.Status);
        Assert.Null(activeDto.FinalScore);
        Assert.Null(activeDto.CompanyScore);

        // Qua ReportDeadline -> Active tự chuyển Grading
        c.Clock.SetUtcNow(new DateTimeOffset(2027, 3, 11, 8, 0, 0, TimeSpan.Zero));
        c.Me.UserId = uMentor.Id;
        c.Me.Role = Role.CompanyMember;
        var gradingForCompany = await c.Svc.GetAsync(i.Id, default);
        Assert.Equal(InternshipStatus.Grading, gradingForCompany.Status);
        Assert.Equal(8.5m, gradingForCompany.CompanyScore);
        Assert.Null(gradingForCompany.FinalScore);
    }

    [Fact]
    public async Task ApproveBatch_needsRevision_and_unregistered_list_work_correctly_AD04()
    {
        var c = CreateCtx();
        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin", FullName = "Giáo vụ", Role = Role.Admin };
        c.Db.Users.Add(admin);
        var (u1, s1) = TestDb.AddStudent(c.Db, "sv_b1");
        var (_, s2) = TestDb.AddStudent(c.Db, "sv_b2");
        var (_, s3) = TestDb.AddStudent(c.Db, "sv_unreg");
        var period = AddOpenPeriod(c.Db, c.Clock);
        var i1 = TestDb.AddInternship(c.Db, period, s1, InternshipStatus.Pending);
        var i2 = TestDb.AddInternship(c.Db, period, s2, InternshipStatus.Pending);
        await c.Db.SaveChangesAsync();

        c.Me.UserId = admin.Id;
        c.Me.Role = Role.Admin;

        await c.Svc.RejectAsync(i1.Id, new ReviewRequest("Bổ sung sđt mentor", null), needsRevision: true, default);
        Assert.Equal(InternshipStatus.NeedsRevision, (await c.Db.Internships.FirstAsync(x => x.Id == i1.Id)).Status);

        var okCount = await c.Svc.ApproveBatchAsync([i1.Id, i2.Id], default);
        Assert.Equal(1, okCount); // i1 đang NeedsRevision nên bỏ qua, i2 được duyệt

        c.Me.UserId = u1.Id;
        c.Me.Role = Role.Student;
        var resubmitted = await c.Svc.SaveAsync(i1.Id, ValidSelfFound(period.Id, submit: true), default);
        Assert.Equal(InternshipStatus.Pending, resubmitted.Status);

        c.Me.UserId = admin.Id;
        c.Me.Role = Role.Admin;
        var unregistered = await c.Svc.UnregisteredAsync(period.Id, default);
        Assert.Single(unregistered);
    }

    [Fact]
    public async Task Resubmitting_needs_revision_preserves_existing_acceptance_letter_when_not_reuploaded()
    {
        var c = CreateCtx();
        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin", FullName = "Giáo vụ", Role = Role.Admin };
        c.Db.Users.Add(admin);
        var (uSv, _) = TestDb.AddStudent(c.Db, "sv_resub");
        var period = AddOpenPeriod(c.Db, c.Clock);
        await c.Db.SaveChangesAsync();

        c.Me.UserId = uSv.Id;
        c.Me.Role = Role.Student;
        var initial = await c.Svc.SaveAsync(null, ValidSelfFound(period.Id, submit: true) with { AcceptanceLetterUrl = "/api/files/acc-original" }, default);

        c.Me.UserId = admin.Id;
        c.Me.Role = Role.Admin;
        await c.Svc.RejectAsync(initial.Id, new ReviewRequest("Cập nhật lại số điện thoại mentor", null), needsRevision: true, default);

        c.Me.UserId = uSv.Id;
        c.Me.Role = Role.Student;
        var resubmitted = await c.Svc.SaveAsync(initial.Id, ValidSelfFound(period.Id, submit: true) with
        {
            MentorPhone = "0912345678",
            AcceptanceLetterUrl = null
        }, default);

        Assert.Equal(InternshipStatus.Pending, resubmitted.Status);
        Assert.Equal("/api/files/acc-original", resubmitted.AcceptanceLetterUrl);
    }

    [Fact]
    public async Task Admin_can_assign_verified_company_to_faculty_assigned_internship_and_blocks_unverified()
    {
        var c = CreateCtx();
        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin", FullName = "Giáo vụ", Role = Role.Admin };
        c.Db.Users.Add(admin);
        var (uSv, _) = TestDb.AddStudent(c.Db, "sv_fa");
        var period = AddOpenPeriod(c.Db, c.Clock, InternshipType.Ttcs);
        var (verifiedCompany, _, _) = TestDb.AddCompany(c.Db, "Tân Cảng Software", "0305556667", CompanyVerifyStatus.Verified);
        var (pendingCompany, _, _) = TestDb.AddCompany(c.Db, "Chưa Duyệt Corp", "0308889991", CompanyVerifyStatus.Pending);
        await c.Db.SaveChangesAsync();

        c.Me.UserId = uSv.Id;
        c.Me.Role = Role.Student;
        var fa = await c.Svc.SaveAsync(null, new InternshipRequest(period.Id, InternshipSource.FacultyAssigned,
            null, null, null, null, null, null, null, null, null, null, Submit: true), default);
        Assert.Null(fa.CompanyId);

        c.Me.UserId = admin.Id;
        c.Me.Role = Role.Admin;

        await Assert.ThrowsAsync<ConflictException>(() =>
            c.Svc.AssignCompanyAsync(fa.Id, new AssignCompanyRequest(pendingCompany.Id, "QA Intern", null, null, null), default));

        var assigned = await c.Svc.AssignCompanyAsync(fa.Id, new AssignCompanyRequest(verifiedCompany.Id, "Backend Intern", null, null, null), default);
        Assert.Equal(verifiedCompany.Id, assigned.CompanyId);
        Assert.Equal("Tân Cảng Software", assigned.CompanyName);
        Assert.Equal("Backend Intern", assigned.PositionTitle);
        Assert.Contains(await c.Db.Notifications.ToListAsync(), n => n.UserId == uSv.Id && n.Type == "CompanyAssigned");
        Assert.Contains(await c.Db.AuditLogs.ToListAsync(), a => a.Action == "AssignCompany" && a.EntityId == fa.Id.ToString());
    }

    [Fact]
    public async Task Security_blocks_company_from_listing_change_requests_and_reading_draft_internships()
    {
        var c = CreateCtx();
        var (uSv, sv) = TestDb.AddStudent(c.Db, "sv_sec");
        var (company, uMentor, _) = TestDb.AddCompany(c.Db, "Secure Corp", "0301112223");
        var period = AddOpenPeriod(c.Db, c.Clock);
        var draft = TestDb.AddInternship(c.Db, period, sv, InternshipStatus.Draft);
        draft.CompanyId = company.Id;
        await c.Db.SaveChangesAsync();

        c.Me.UserId = uMentor.Id;
        c.Me.Role = Role.CompanyMember;
        await Assert.ThrowsAsync<ForbiddenException>(() => c.Svc.ListChangeRequestsAsync(default));
        await Assert.ThrowsAsync<ForbiddenException>(() => c.Svc.LoadForUserAsync(draft.Id, default, false));
    }

    [Fact]
    public async Task Change_request_blocks_duplicate_while_lecturer_approved_validates_fields_and_releases_offer_quota_BR13_BR22()
    {
        var c = CreateCtx();
        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin", FullName = "Giáo vụ", Role = Role.Admin };
        c.Db.Users.Add(admin);
        var (uSv, sv) = TestDb.AddStudent(c.Db, "sv_cr2");
        var (uGv, _) = TestDb.AddLecturer(c.Db, "gv_cr2");
        var (company, uMentor, _) = TestDb.AddCompany(c.Db, "Offer Corp", "0307778889");
        var period = AddOpenPeriod(c.Db, c.Clock);
        var post = TestDb.AddJobPost(c.Db, period, company, quota: 1, acceptedCount: 1, status: JobPostStatus.QuotaReached,
            deadline: c.Clock.GetUtcNow().UtcDateTime.AddDays(5));
        var app = TestDb.AddOfferApplication(c.Db, post, sv);
        var i = TestDb.AddInternship(c.Db, period, sv, InternshipStatus.Active);
        i.Source = InternshipSource.SystemOffer;
        i.CompanyId = company.Id;
        i.ApplicationId = app.Id;
        i.MentorUserId = uMentor.Id;
        i.LecturerId = uGv.Id;
        await c.Db.SaveChangesAsync();

        c.Me.UserId = uSv.Id;
        c.Me.Role = Role.Student;
        await Assert.ThrowsAsync<BadRequestException>(() =>
            c.Svc.CreateChangeRequestAsync(i.Id, new CreateChangeRequest(ChangeRequestType.ChangeCompany, "Đổi nơi thực tập phù hợp", "", null, null), default));
        await Assert.ThrowsAsync<BadRequestException>(() =>
            c.Svc.CreateChangeRequestAsync(i.Id, new CreateChangeRequest(ChangeRequestType.ChangeCompany, "Đổi nơi thực tập phù hợp", "Công ty Mới", "123", null), default));

        var cr = await c.Svc.CreateChangeRequestAsync(i.Id, new CreateChangeRequest(
            ChangeRequestType.ChangeCompany, "Chuyển sang đơn vị phù hợp chuyên ngành", "Công ty Mới", "0319998887", "Cao Lãnh"), default);

        c.Me.UserId = uGv.Id;
        c.Me.Role = Role.Lecturer;
        await c.Svc.DecideChangeRequestAsync(cr.Id, new ChangeDecisionRequest(true, "GVHD đồng ý"), default);

        // Không được tạo thêm yêu cầu khi yêu cầu hiện tại đang LecturerApproved chờ Giáo vụ
        c.Me.UserId = uSv.Id;
        c.Me.Role = Role.Student;
        await Assert.ThrowsAsync<ConflictException>(() =>
            c.Svc.CreateChangeRequestAsync(i.Id, new CreateChangeRequest(ChangeRequestType.CancelInternship, "Xin hủy thêm", null, null, null), default));

        c.Me.UserId = admin.Id;
        c.Me.Role = Role.Admin;
        await c.Svc.DecideChangeRequestAsync(cr.Id, new ChangeDecisionRequest(true, "Giáo vụ duyệt"), default);

        var updated = await c.Db.Internships.FirstAsync(x => x.Id == i.Id);
        Assert.Equal("Công ty Mới", updated.CompanyName);
        Assert.Equal(InternshipSource.SelfFound, updated.Source);
        Assert.Null(updated.CompanyId);
        Assert.Null(updated.MentorUserId);
        Assert.Null(updated.ApplicationId);
        var reloadedPost = await c.Db.JobPosts.FirstAsync(p => p.Id == post.Id);
        Assert.Equal(0, reloadedPost.AcceptedCount);
        Assert.Equal(JobPostStatus.Open, reloadedPost.Status);
    }

    [Fact]
    public async Task AutoAssign_excludes_existing_reviewer_BR10_and_save_blocks_period_mismatch()
    {
        var c = CreateCtx();
        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin", FullName = "Giáo vụ", Role = Role.Admin };
        c.Db.Users.Add(admin);
        var (uGv1, _) = TestDb.AddLecturer(c.Db, "gv_rev1", maxStudents: 10);
        var (uGv2, _) = TestDb.AddLecturer(c.Db, "gv_rev2", maxStudents: 10);
        var (uSv1, sv1) = TestDb.AddStudent(c.Db, "sv_aa1");
        var (_, sv2) = TestDb.AddStudent(c.Db, "sv_aa2");
        var period1 = AddOpenPeriod(c.Db, c.Clock);
        var period2 = AddOpenPeriod(c.Db, c.Clock, InternshipType.Ttcs);

        // gv2 đã có 1 SV hướng dẫn, gv1 chưa có ai nhưng đang là GVPB của sv1 -> AutoAssign phải tránh gv1 (BR-10)
        var existingLoad = TestDb.AddInternship(c.Db, period1, sv2, InternshipStatus.Approved);
        existingLoad.LecturerId = uGv2.Id;
        var target = TestDb.AddInternship(c.Db, period1, sv1, InternshipStatus.Pending);
        target.ReviewerId = uGv1.Id;
        await c.Db.SaveChangesAsync();

        c.Me.UserId = admin.Id;
        c.Me.Role = Role.Admin;
        var res = await c.Svc.AutoAssignAsync(period1.Id, default);
        Assert.Equal(1, res.Assigned);
        var reloaded = await c.Db.Internships.FirstAsync(x => x.Id == target.Id);
        Assert.Equal(uGv2.Id, reloaded.LecturerId);
        Assert.NotEqual(reloaded.ReviewerId, reloaded.LecturerId);

        // Đổi PeriodId khi sửa bản Draft/Pending bị chặn
        var draft = TestDb.AddInternship(c.Db, period2, sv2, InternshipStatus.Draft);
        await c.Db.SaveChangesAsync();
        c.Me.UserId = sv2.UserId;
        c.Me.Role = Role.Student;
        await Assert.ThrowsAsync<BadRequestException>(() =>
            c.Svc.SaveAsync(draft.Id, ValidSelfFound(period1.Id, submit: false), default));
    }

    [Fact]
    public async Task AuthorizeRead_and_List_projections_enforce_rbac_and_masking_cleanly()
    {
        var c = CreateCtx();
        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin", FullName = "Giáo vụ", Role = Role.Admin };
        c.Db.Users.Add(admin);
        var (uGv1, _) = TestDb.AddLecturer(c.Db, "gv_auth1");
        var (uGv2, _) = TestDb.AddLecturer(c.Db, "gv_auth2");
        var (uSv1, sv1) = TestDb.AddStudent(c.Db, "sv_auth1");
        var (uSv2, _) = TestDb.AddStudent(c.Db, "sv_auth2");
        var (company, uMentor, _) = TestDb.AddCompany(c.Db, "Auth Tech", "0304445556");
        var period = AddOpenPeriod(c.Db, c.Clock);

        var i = TestDb.AddInternship(c.Db, period, sv1, InternshipStatus.Grading, published: false, locked: true, score: 8.8m);
        i.LecturerId = uGv1.Id;
        i.ReviewerId = uGv2.Id;
        i.CompanyId = company.Id;
        i.CompanyScore = 9.0m;
        await c.Db.SaveChangesAsync();

        c.Me.UserId = uSv2.Id; c.Me.Role = Role.Student;
        await Assert.ThrowsAsync<ForbiddenException>(() => c.Svc.AuthorizeReadAsync(i.Id, default));

        c.Me.UserId = uGv2.Id; c.Me.Role = Role.Lecturer; // Reviewer can read
        var revInfo = await c.Svc.AuthorizeReadAsync(i.Id, default);
        Assert.Equal(i.Id, revInfo.Id);

        c.Me.UserId = uSv1.Id; c.Me.Role = Role.Student;
        var svList = await c.Svc.ListAsync(new InternshipFilter(null, null, null, null), 1, 20, default);
        var svItem = Assert.Single(svList.Items);
        Assert.Equal("GV gv_auth1", svItem.LecturerName);
        Assert.Equal("GV gv_auth2", svItem.ReviewerName);
        Assert.Null(svItem.FinalScore); // Masked until published

        c.Me.UserId = uMentor.Id; c.Me.Role = Role.CompanyMember;
        var cmpList = await c.Svc.ListAsync(new InternshipFilter(null, null, null, null), 1, 20, default);
        var cmpItem = Assert.Single(cmpList.Items);
        Assert.Equal(9.0m, cmpItem.CompanyScore);
        Assert.Null(cmpItem.FinalScore);
    }

    [Fact]
    public async Task Assign_blocks_completed_assignCompany_clears_stale_mentor_and_decideChange_blocks_terminal_internship()
    {
        var c = CreateCtx();
        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin", FullName = "Giáo vụ", Role = Role.Admin };
        c.Db.Users.Add(admin);
        var (uGv, _) = TestDb.AddLecturer(c.Db, "gv_cmp");
        var (uSv1, sv1) = TestDb.AddStudent(c.Db, "sv_cmp1");
        var (_, sv2) = TestDb.AddStudent(c.Db, "sv_cmp2");
        var (co1, uMentor1, _) = TestDb.AddCompany(c.Db, "Công ty 1", "0301000001");
        var (co2, _, _) = TestDb.AddCompany(c.Db, "Công ty 2", "0301000002");
        var period = AddOpenPeriod(c.Db, c.Clock);
        var post = TestDb.AddJobPost(c.Db, period, co1, quota: 1, acceptedCount: 1, status: JobPostStatus.QuotaReached,
            deadline: c.Clock.GetUtcNow().UtcDateTime.AddDays(5));
        var app = TestDb.AddOfferApplication(c.Db, post, sv1);

        var passed = TestDb.AddInternship(c.Db, period, sv2, InternshipStatus.Passed, published: true, locked: true, score: 8.5m);

        var active = TestDb.AddInternship(c.Db, period, sv1, InternshipStatus.Active);
        active.Source = InternshipSource.SystemOffer;
        active.CompanyId = co1.Id;
        active.ApplicationId = app.Id;
        active.MentorUserId = uMentor1.Id;
        active.LecturerId = uGv.Id;
        await c.Db.SaveChangesAsync();

        // SV1 gửi yêu cầu hủy khi đang Active
        c.Me.UserId = uSv1.Id; c.Me.Role = Role.Student;
        var cr = await c.Svc.CreateChangeRequestAsync(active.Id, new CreateChangeRequest(ChangeRequestType.CancelInternship, "Xin hủy vì đổi lịch", null, null, null), default);

        // Chặn phân công lại GV trên hồ sơ đã Passed
        c.Me.UserId = admin.Id; c.Me.Role = Role.Admin;
        await Assert.ThrowsAsync<ConflictException>(() => c.Svc.AssignAsync(passed.Id, new AssignRequest(uGv.Id, null), default));

        // Gán sang công ty khác: xóa MentorUserId/ApplicationId cũ & hoàn chỉ tiêu Offer cũ
        await c.Svc.AssignCompanyAsync(active.Id, new AssignCompanyRequest(co2.Id, "Dev Intern", null, null, null), default);
        var updated = await c.Db.Internships.FirstAsync(x => x.Id == active.Id);
        Assert.Equal(co2.Id, updated.CompanyId);
        Assert.Null(updated.MentorUserId);
        Assert.Null(updated.ApplicationId);
        var updatedPost = await c.Db.JobPosts.FirstAsync(x => x.Id == post.Id);
        Assert.Equal(0, updatedPost.AcceptedCount);
        Assert.Equal(JobPostStatus.Open, updatedPost.Status);

        // Nếu hồ sơ chuyển sang Grading thì không cho duyệt chấp thuận yêu cầu đổi/hủy cũ nữa
        updated.Status = InternshipStatus.Grading;
        await c.Db.SaveChangesAsync();
        await Assert.ThrowsAsync<ConflictException>(() => c.Svc.DecideChangeRequestAsync(cr.Id, new ChangeDecisionRequest(true, "Duyệt muộn"), default));
    }

    [Fact]
    public async Task Assign_requires_at_least_one_role_id()
    {
        var c = CreateCtx();
        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin", FullName = "Giáo vụ", Role = Role.Admin };
        c.Db.Users.Add(admin);
        var (_, sv) = TestDb.AddStudent(c.Db, "sv_asg_req");
        var period = AddOpenPeriod(c.Db, c.Clock);
        var i = TestDb.AddInternship(c.Db, period, sv, InternshipStatus.Approved);
        await c.Db.SaveChangesAsync();

        c.Me.UserId = admin.Id; c.Me.Role = Role.Admin;
        await Assert.ThrowsAsync<BadRequestException>(() => c.Svc.AssignAsync(i.Id, new AssignRequest(null, null), default));
    }

    [Fact]
    public async Task ProjectDtos_populates_student_academic_meta_exception_cancellation_and_company_feedback()
    {
        var c = CreateCtx();
        var admin = new User { Email = "admin@dthu.edu.vn", Username = "admin", FullName = "Giáo vụ", Role = Role.Admin };
        c.Db.Users.Add(admin);
        var (uSv, sv) = TestDb.AddStudent(c.Db, "sv_dto", credits: 118, passedTtcs: true);
        sv.ClassName = "DHCNTT22B";
        var (uSv2, sv2) = TestDb.AddStudent(c.Db, "sv_dto2", credits: 95, passedTtcs: false);
        sv2.ClassName = "DHCNTT23A";
        var (company, _, _) = TestDb.AddCompany(c.Db, "DTO Partner", "0306667778");
        var period = AddOpenPeriod(c.Db, c.Clock);

        var i1 = TestDb.AddInternship(c.Db, period, sv, InternshipStatus.Grading);
        i1.CompanyId = company.Id;
        i1.EligibilityExceptionReason = "Khoa đồng ý ngoại lệ tín chỉ";

        var i2 = TestDb.AddInternship(c.Db, period, sv2, InternshipStatus.Approved);
        await c.Db.SaveChangesAsync();

        var notifier = new Notifier(c.Db, c.Me);
        var files = new FileService(c.Db, c.Me, new MemoryStorage(), c.Svc);
        var tracking = new TrackingService(c.Db, c.Me, notifier, c.Svc, files, c.Clock);

        c.Me.UserId = uSv.Id; c.Me.Role = Role.Student;
        await tracking.SubmitFeedbackAsync(i1.Id, new FeedbackRequest(5, "Môi trường chuyên nghiệp"), default);

        c.Me.UserId = admin.Id; c.Me.Role = Role.Admin;
        await c.Svc.CancelAsync(i2.Id, "Sinh viên bảo lưu học kỳ", default);

        var dto1 = await c.Svc.GetAsync(i1.Id, default);
        Assert.Equal("DHCNTT22B", dto1.StudentClassName);
        Assert.Equal(118, dto1.StudentCredits);
        Assert.True(dto1.StudentHasPassedTtcs);
        Assert.Equal("Khoa đồng ý ngoại lệ tín chỉ", dto1.EligibilityExceptionReason);
        Assert.NotNull(dto1.CompanyFeedback);
        Assert.Equal(5, dto1.CompanyFeedback!.Rating);
        Assert.Equal("Môi trường chuyên nghiệp", dto1.CompanyFeedback.Comment);

        var list = await c.Svc.ListAsync(new InternshipFilter(period.Id, null, null, null), 1, 20, default);
        var dto2 = Assert.Single(list.Items, x => x.Id == i2.Id);
        Assert.Equal("DHCNTT23A", dto2.StudentClassName);
        Assert.Equal(95, dto2.StudentCredits);
        Assert.False(dto2.StudentHasPassedTtcs);
        Assert.Equal("Sinh viên bảo lưu học kỳ", dto2.CancellationReason);
        Assert.Null(dto2.CompanyFeedback);
    }
}
