using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Internship.Application.Common.Options;
using Internship.Application.Services;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Internship.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Internship.Application.UnitTests;

public sealed class MemberTwoTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    [Fact]
    public async Task Login_accepts_mssv_and_email_and_tokens_carry_the_role()
    {
        await using var db = TestDb.Create();
        var (user, _) = TestDb.AddStudent(db, "sv001");
        var hasher = new PasswordHasher();
        user.PasswordHash = hasher.Hash("TestPass@123");
        await db.SaveChangesAsync(Ct);
        var me = new FakeCurrentUser(user.Id, Role.Student);
        var auth = Auth(db, me, hasher, new FakeTimeProvider());

        foreach (var identifier in new[] { " SV001 ", user.Email.ToUpperInvariant() })
        {
            var result = await auth.LoginAsync(new(identifier, "TestPass@123"), Ct);
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(result.AccessToken);
            Assert.Equal(user.Id.ToString(), jwt.Subject);
            Assert.Equal("Student", jwt.Claims.Single(c => c.Type == ClaimTypes.Role).Value);
            Assert.Equal("sv001", result.User.Student!.StudentCode);
        }
    }

    [Fact]
    public async Task Five_failed_attempts_lock_the_account_and_change_password_invalidates_the_revision()
    {
        await using var db = TestDb.Create();
        var (user, _) = TestDb.AddStudent(db, "sv001");
        var hasher = new PasswordHasher();
        user.PasswordHash = hasher.Hash("TestPass@123");
        await db.SaveChangesAsync(Ct);
        var me = new FakeCurrentUser(user.Id, Role.Student);
        var clock = new FakeTimeProvider();
        var auth = Auth(db, me, hasher, clock);

        for (var attempt = 0; attempt < 5; attempt++)
            await Assert.ThrowsAsync<UnauthorizedException>(() => auth.LoginAsync(new(user.Username, "Sai mat khau"), Ct));
        Assert.Equal(clock.GetUtcNow().UtcDateTime.AddMinutes(15), user.LockoutEndUtc);
        await Assert.ThrowsAsync<UnauthorizedException>(() => auth.LoginAsync(new(user.Username, "TestPass@123"), Ct));

        clock.Advance(TimeSpan.FromMinutes(15));
        await auth.LoginAsync(new(user.Email, "TestPass@123"), Ct);
        Assert.Null(user.LockoutEndUtc);
        await Assert.ThrowsAsync<BadRequestException>(() => auth.ChangePasswordAsync(new("Sai mat khau", "Password@456"), Ct));
        await auth.ChangePasswordAsync(new("TestPass@123", "Password@456"), Ct);
        Assert.Equal(clock.GetUtcNow().UtcDateTime, user.UpdatedAt);
        await Assert.ThrowsAsync<UnauthorizedException>(() => auth.LoginAsync(new(user.Email, "TestPass@123"), Ct));
        await auth.LoginAsync(new(user.Username, "Password@456"), Ct);
    }

    [Fact]
    public async Task Import_keeps_zero_credits_skips_duplicates_and_reports_invalid_rows_for_both_roles()
    {
        await using var db = TestDb.Create();
        var me = new FakeCurrentUser(Guid.NewGuid(), Role.Admin);
        var service = Accounts(db, me);
        var student = new ImportStudentRow("SV10", "Sinh viên mới", "sv10@example.test", "CNTT01", "CNTT", 0, false);
        var students = await service.ImportStudentsAsync(
            [student, student with { StudentCode = "sv10", Email = "other@example.test" },
             student with { StudentCode = "SV11", Credits = -1 }, null!], Ct);
        Assert.Equal((1, 1, 2), (students.Created, students.Skipped, students.Failed));
        Assert.Equal(0, (await db.Students.SingleAsync(Ct)).Credits);
        var lecturer = new ImportLecturerRow("GV06", "Giảng viên mới", "gv06@example.test", "CNTT", null, null);
        var lecturers = await service.ImportLecturersAsync([lecturer,
            lecturer with { LecturerCode = "GV07", Email = "SV10@example.test" },
            lecturer with { LecturerCode = "GV08", MaxStudents = 0 }], Ct);
        Assert.Equal((1, 1, 1), (lecturers.Created, lecturers.Skipped, lecturers.Failed));
        Assert.Equal(15, (await db.Lecturers.SingleAsync(Ct)).MaxStudents);
        Assert.Equal(2, await db.AuditLogs.CountAsync(Ct));
    }

    [Fact]
    public async Task Lock_and_unlock_preserve_account_reset_lockout_and_are_audited()
    {
        await using var db = TestDb.Create();
        var (user, _) = TestDb.AddStudent(db, "sv001");
        user.LockoutEndUtc = DateTime.UtcNow.AddMinutes(15);
        user.FailedLoginCount = 3;
        await db.SaveChangesAsync(Ct);
        var service = Accounts(db, new FakeCurrentUser(Guid.NewGuid(), Role.Admin));
        await service.SetStatusAsync(user.Id, UserStatus.Locked, Ct);
        var locked = await service.ListUsersAsync(Role.Student, "sv001", 1, 10, Ct, UserStatus.Locked);
        Assert.Equal(user.Id, Assert.Single(locked.Items).Id);
        var revision = user.UpdatedAt;
        await service.SetStatusAsync(user.Id, UserStatus.Active, Ct);
        Assert.True(user.UpdatedAt > revision);
        Assert.Equal(UserStatus.Active, user.Status);
        Assert.Null(user.LockoutEndUtc);
        Assert.Equal(0, user.FailedLoginCount);
        Assert.Equal(2, await db.AuditLogs.CountAsync(Ct));
        Assert.Single(await db.Students.ToListAsync(Ct));
    }

    [Fact]
    public async Task Profile_updates_are_partial_and_cv_access_follows_current_consent_and_company()
    {
        await using var db = TestDb.Create();
        var (studentUser, student) = TestDb.AddStudent(db, "sv001");
        var (otherStudent, _) = TestDb.AddStudent(db, "sv002");
        var (company, employer, _) = TestDb.AddCompany(db, memberRole: CompanyMemberRole.Hr);
        var (_, outsider, _) = TestDb.AddCompany(db, "Đơn vị khác", "0101234568");
        var period = TestDb.AddPeriod(db);
        var post = TestDb.AddJobPost(db, period, company);
        var application = TestDb.AddOfferApplication(db, post, student);
        await db.SaveChangesAsync(Ct);
        var me = new FakeCurrentUser(studentUser.Id, Role.Student);
        var accounts = Accounts(db, me);
        var files = new FileService(db, me, new MemoryStorage(), TestDb.CreateInternshipService(db, me));
        using var content = new MemoryStream([1, 2, 3]);
        var cv = await files.UploadAsync(content, "CV.pdf", content.Length, "cv", Ct);
        application.CvUrl = cv.Url;
        await accounts.UpdateStudentProfileAsync(new("0900000000", "C#, SQL", "Giới thiệu", cv.Url, true), Ct);

        var info = await Auth(db, me, new PasswordHasher(), new FakeTimeProvider()).MeAsync(Ct);
        Assert.Equal("CV.pdf", info.Student!.CvFileName);

        me.UserId = otherStudent.Id;
        await Assert.ThrowsAsync<ForbiddenException>(() => files.OpenAsync(cv.Id, Ct));
        await Assert.ThrowsAsync<BadRequestException>(() => accounts.UpdateStudentProfileAsync(new(null, null, null, cv.Url, null), Ct));

        me.UserId = outsider.Id; me.Role = Role.CompanyMember;
        await Assert.ThrowsAsync<ForbiddenException>(() => files.OpenAsync(cv.Id, Ct));
        me.UserId = employer.Id;
        await using (var stream = (await files.OpenAsync(cv.Id, Ct)).Stream)
            Assert.Equal(3, stream.Length);

        me.UserId = studentUser.Id; me.Role = Role.Student;
        await accounts.UpdateStudentProfileAsync(new(null, null, null, null, false), Ct);
        Assert.Equal(cv.Url, student.CvUrl);
        Assert.Equal("Giới thiệu", student.Bio);
        Assert.Equal("C#, SQL", student.Skills);
        Assert.False(student.CvShareConsent);
        me.UserId = employer.Id; me.Role = Role.CompanyMember;
        await Assert.ThrowsAsync<ForbiddenException>(() => files.OpenAsync(cv.Id, Ct));
    }

    [Fact]
    public async Task Create_update_open_close_and_visibility_follow_the_period_lifecycle()
    {
        await using var db = TestDb.Create();
        var (student, _) = TestDb.AddStudent(db, "sv001");
        await db.SaveChangesAsync(Ct);
        var admin = Guid.NewGuid();
        var me = new FakeCurrentUser(admin, Role.Admin);
        var service = Periods(db, me);
        var request = Request(InternshipType.Tttn);
        var period = await service.CreateAsync(request, Ct);
        Assert.Equal(PeriodStatus.Draft, period.Status);
        Assert.Equal(110, period.Config.MinCredits);
        Assert.True(period.Config.RequirePassedTtcs);
        Assert.Empty(await service.ListPublicAsync(Ct));

        me.UserId = student.Id; me.Role = Role.Student;
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(period.Id, Ct));
        await Assert.ThrowsAsync<NotFoundException>(() => service.CheckEligibilityAsync(student.Id, period.Id, Ct));

        me.UserId = admin; me.Role = Role.Admin;
        var edited = await service.UpdateAsync(period.Id, request with { Name = "Đợt đã đổi tên" }, Ct);
        Assert.Equal("Đợt đã đổi tên", edited.Name);
        await Assert.ThrowsAsync<ConflictException>(() => service.CloseAsync(period.Id, Ct));
        await service.OpenAsync(period.Id, Ct);
        Assert.Single(await service.ListPublicAsync(Ct));
        Assert.Contains(await db.Notifications.ToListAsync(Ct), item => item.UserId == student.Id);
        await service.CloseAsync(period.Id, Ct);
        Assert.Equal(PeriodStatus.Closed, (await service.GetAsync(period.Id, Ct)).Status);
        await Assert.ThrowsAsync<ConflictException>(() => service.UpdateAsync(period.Id, request, Ct));
        Assert.Equal(4, await db.AuditLogs.CountAsync(Ct));
    }

    [Fact]
    public async Task Weight_validation_rejects_a_bad_total_and_values_outside_zero_to_one()
    {
        await using var db = TestDb.Create();
        var service = Periods(db, new FakeCurrentUser(Guid.NewGuid(), Role.Admin));
        var request = Request(InternshipType.Ttcs);
        var cfg = PeriodConfig.DefaultFor(InternshipType.Ttcs);
        cfg.CompanyWeight = 0.3m;
        await Assert.ThrowsAsync<BadRequestException>(() => service.CreateAsync(request with { Config = cfg }, Ct));
        cfg.CompanyWeight = 0.5m;
        cfg.ReviewerWeight = -0.1m;
        await Assert.ThrowsAsync<BadRequestException>(() => service.CreateAsync(request with { Config = cfg }, Ct));
        Assert.Empty(await db.Periods.ToListAsync(Ct));
    }

    [Fact]
    public async Task Eligibility_reports_credits_ttcs_and_duplicate_only_for_a_valid_enrollment()
    {
        await using var db = TestDb.Create();
        var (user, student) = TestDb.AddStudent(db, "sv001", 65, false);
        var ttcs = TestDb.AddPeriod(db, InternshipType.Ttcs);
        var tttn = TestDb.AddPeriod(db, InternshipType.Tttn);
        await db.SaveChangesAsync(Ct);
        var service = Periods(db, new FakeCurrentUser(user.Id, Role.Student));
        var basic = await service.CheckEligibilityAsync(user.Id, ttcs.Id, Ct);
        Assert.False(basic.Eligible);
        Assert.Contains("Thiếu 5 tín chỉ", Assert.Single(basic.Reasons));
        var graduation = await service.CheckEligibilityAsync(user.Id, tttn.Id, Ct);
        Assert.Equal(2, graduation.Reasons.Count);
        Assert.Contains(graduation.Reasons, reason => reason.Contains("Thiếu 45 tín chỉ"));

        student.Credits = 110;
        student.HasPassedTtcs = true;
        var enrollment = TestDb.AddInternship(db, tttn, student, InternshipStatus.Rejected);
        await db.SaveChangesAsync(Ct);
        Assert.True((await service.CheckEligibilityAsync(user.Id, tttn.Id, Ct)).Eligible);
        enrollment.Status = InternshipStatus.Pending;
        await db.SaveChangesAsync(Ct);
        Assert.Contains("Đã có đăng ký", Assert.Single((await service.CheckEligibilityAsync(user.Id, tttn.Id, Ct)).Reasons));
    }

    [Theory]
    [InlineData(InternshipStatus.Pending)]
    [InlineData(InternshipStatus.NeedsRevision)]
    [InlineData(InternshipStatus.Approved)]
    [InlineData(InternshipStatus.Active)]
    [InlineData(InternshipStatus.Grading)]
    [InlineData(InternshipStatus.Passed)]
    [InlineData(InternshipStatus.Failed)]
    public async Task Close_conflicts_and_preserves_the_open_period(InternshipStatus status)
    {
        await using var db = TestDb.Create();
        var (_, student) = TestDb.AddStudent(db, "sv001");
        var period = TestDb.AddPeriod(db);
        TestDb.AddInternship(db, period, student, status);
        await db.SaveChangesAsync(Ct);
        var service = Periods(db, new FakeCurrentUser(Guid.NewGuid(), Role.Admin));

        await Assert.ThrowsAsync<ConflictException>(() => service.CloseAsync(period.Id, Ct));
        Assert.Equal(PeriodStatus.Open, (await service.GetAsync(period.Id, Ct)).Status);
    }

    [Fact]
    public async Task Close_allows_published_final_scores_and_apply_preserves_unspecified_dates_as_utc()
    {
        await using var db = TestDb.Create();
        var (_, student) = TestDb.AddStudent(db, "sv001");
        var service = Periods(db, new FakeCurrentUser(Guid.NewGuid(), Role.Admin));
        var start = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var created = await service.CreateAsync(new("Đợt UTC", InternshipType.Ttcs,
            start, start.AddDays(5), start.AddDays(7), start.AddDays(60), start.AddDays(65), start.AddDays(75), null), Ct);
        Assert.Equal(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), created.RegisterStart);

        await service.OpenAsync(created.Id, Ct);
        var periodEntity = await db.Periods.SingleAsync(p => p.Id == created.Id, Ct);
        var internship = TestDb.AddInternship(db, periodEntity, student, InternshipStatus.Passed);
        internship.IsScorePublished = true;
        await db.SaveChangesAsync(Ct);

        await service.CloseAsync(created.Id, Ct);
        Assert.Equal(PeriodStatus.Closed, (await service.GetAsync(created.Id, Ct)).Status);
    }

    [Fact]
    public async Task SetStatusAsync_active_clears_temp_lockout_and_profile_rejects_oversized_fields()
    {
        await using var db = TestDb.Create();
        var (user, _) = TestDb.AddStudent(db, "sv_lock");
        user.Status = UserStatus.Active;
        user.FailedLoginCount = 5;
        user.LockoutEndUtc = DateTime.UtcNow.AddMinutes(15);
        await db.SaveChangesAsync(Ct);

        var accounts = Accounts(db, new FakeCurrentUser(Guid.NewGuid(), Role.Admin));
        await accounts.SetStatusAsync(user.Id, UserStatus.Active, Ct);
        Assert.Equal(0, user.FailedLoginCount);
        Assert.Null(user.LockoutEndUtc);
        Assert.Contains(await db.AuditLogs.ToListAsync(Ct), a => a.Action == "UnlockBruteForceLockout");

        var svAccounts = Accounts(db, new FakeCurrentUser(user.Id, Role.Student));
        await Assert.ThrowsAsync<BadRequestException>(() =>
            svAccounts.UpdateStudentProfileAsync(new(new string('9', 31), null, null, null, null), Ct));
        await Assert.ThrowsAsync<BadRequestException>(() =>
            svAccounts.UpdateStudentProfileAsync(new(null, new string('a', 1001), null, null, null), Ct));
        await Assert.ThrowsAsync<BadRequestException>(() =>
            svAccounts.UpdateStudentProfileAsync(new(null, null, new string('b', 2001), null, null), Ct));
    }

    private static AuthService Auth(Infrastructure.Persistence.AppDbContext db, FakeCurrentUser me, PasswordHasher hasher, FakeTimeProvider clock) =>
        new(db, hasher, new JwtService(Options.Create(new JwtOptions { Key = new string('x', 48) }), clock), me, new Notifier(db, me), clock);

    private static AccountService Accounts(Infrastructure.Persistence.AppDbContext db, FakeCurrentUser me) =>
        new(db, me, new PasswordHasher(), new Notifier(db, me), new FakeTimeProvider());

    private static PeriodService Periods(Infrastructure.Persistence.AppDbContext db, FakeCurrentUser me) =>
        new(db, new Notifier(db, me), new FakeTimeProvider(), me);

    private static PeriodRequest Request(InternshipType type)
    {
        var start = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        return new("Đợt kiểm thử", type, start, start.AddDays(5), start.AddDays(7),
            start.AddDays(80), start.AddDays(85), start.AddDays(95), null);
    }
}
