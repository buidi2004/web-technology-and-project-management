using Internship.Application.Services;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using JobApplication = Internship.Domain.Entities.Application;

namespace Internship.Application.UnitTests.Recruitment;

public class ApplicationServiceTests
{
    private sealed record Fixture(
        Infrastructure.Persistence.AppDbContext Db,
        FakeCurrentUser Me,
        FakeTimeProvider Clock,
        ApplicationService Service);

    private static Fixture CreateFixture()
    {
        var db = TestDb.Create();
        var me = new FakeCurrentUser();
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        var notifier = new Notifier(db, me);
        var periods = new PeriodService(db, notifier, clock, me);
        return new Fixture(db, me, clock, new ApplicationService(db, me, notifier, periods, clock));
    }

    private static (User StudentUser, StudentProfile Student, Company Company, User Mentor, InternshipPeriod Period, JobPost Post)
        AddApplicationData(Infrastructure.Persistence.AppDbContext db, string suffix = "1")
    {
        var (studentUser, student) = TestDb.AddStudent(db, $"student-{suffix}");
        student.CvShareConsent = true;
        student.CvUrl = "/api/files/cv.pdf";
        var (company, mentor, _) = TestDb.AddCompany(db, $"Company {suffix}", $"1000000{suffix}");
        var period = TestDb.AddPeriod(db);
        var post = TestDb.AddJobPost(db, period, company, quota: 10);
        return (studentUser, student, company, mentor, period, post);
    }

    [Fact]
    public async Task Apply_is_rejected_when_job_type_does_not_match_period()
    {
        var f = CreateFixture();
        var data = AddApplicationData(f.Db);
        data.Post.InternshipType = data.Period.Type == InternshipType.Tttn
            ? InternshipType.Ttcs
            : InternshipType.Tttn;
        await f.Db.SaveChangesAsync();

        f.Me.UserId = data.StudentUser.Id;
        f.Me.Role = Role.Student;

        await Assert.ThrowsAsync<ConflictException>(() =>
            f.Service.ApplyAsync(new ApplyRequest(data.Post.Id, null, null), default));
    }

    [Fact]
    public async Task Reapply_to_same_post_is_allowed_after_withdrawal()
    {
        var f = CreateFixture();
        var data = AddApplicationData(f.Db);
        await f.Db.SaveChangesAsync();

        f.Me.UserId = data.StudentUser.Id;
        f.Me.Role = Role.Student;
        var first = await f.Service.ApplyAsync(new ApplyRequest(data.Post.Id, null, null), default);
        await f.Service.WithdrawAsync(first.Id, default);

        var second = await f.Service.ApplyAsync(new ApplyRequest(data.Post.Id, null, null), default);

        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(ApplicationStatus.Sent, second.Status);
    }

    [Theory]
    [InlineData(ApplicationStatus.Rejected)]
    [InlineData(ApplicationStatus.Expired)]
    public async Task Reapply_to_same_post_is_allowed_after_terminal_status(ApplicationStatus terminalStatus)
    {
        var f = CreateFixture();
        var data = AddApplicationData(f.Db);
        await f.Db.SaveChangesAsync();

        f.Me.UserId = data.StudentUser.Id;
        f.Me.Role = Role.Student;
        var first = await f.Service.ApplyAsync(new ApplyRequest(data.Post.Id, null, null), default);
        var stored = await f.Db.Applications.FirstAsync(application => application.Id == first.Id);
        stored.Status = terminalStatus;
        await f.Db.SaveChangesAsync();

        var second = await f.Service.ApplyAsync(new ApplyRequest(data.Post.Id, null, null), default);

        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal(ApplicationStatus.Sent, second.Status);
    }

    [Fact]
    public async Task Fifth_active_application_is_allowed_sixth_is_blocked_then_withdrawal_frees_a_slot()
    {
        var f = CreateFixture();
        var data = AddApplicationData(f.Db);
        var posts = new[] { data.Post };
        for (var index = 2; index <= 6; index++)
            posts = [.. posts, TestDb.AddJobPost(f.Db, data.Period, data.Company, quota: 10)];
        await f.Db.SaveChangesAsync();

        f.Me.UserId = data.StudentUser.Id;
        f.Me.Role = Role.Student;
        var applications = new List<ApplicationDto>();
        foreach (var post in posts.Take(5))
            applications.Add(await f.Service.ApplyAsync(new ApplyRequest(post.Id, null, null), default));

        await Assert.ThrowsAsync<ConflictException>(() =>
            f.Service.ApplyAsync(new ApplyRequest(posts[5].Id, null, null), default));
        await f.Service.WithdrawAsync(applications[0].Id, default);

        var sixth = await f.Service.ApplyAsync(new ApplyRequest(posts[5].Id, null, null), default);
        Assert.Equal(ApplicationStatus.Sent, sixth.Status);
    }

    [Fact]
    public async Task Offer_terms_are_required_and_used_to_create_the_internship()
    {
        var f = CreateFixture();
        var data = AddApplicationData(f.Db);
        await f.Db.SaveChangesAsync();

        f.Me.UserId = data.StudentUser.Id;
        f.Me.Role = Role.Student;
        var application = await f.Service.ApplyAsync(new ApplyRequest(data.Post.Id, null, null), default);

        f.Me.UserId = data.Mentor.Id;
        f.Me.Role = Role.CompanyMember;
        await f.Service.DecideAsync(application.Id,
            new ApplicationDecisionRequest(ApplicationStatus.UnderReview, null, null, null, null), default);
        await Assert.ThrowsAsync<BadRequestException>(() => f.Service.DecideAsync(application.Id,
            new ApplicationDecisionRequest(ApplicationStatus.Offered, null, null, null, null), default));
        await Assert.ThrowsAsync<BadRequestException>(() => f.Service.DecideAsync(application.Id,
            new ApplicationDecisionRequest(ApplicationStatus.Offered, null, null, null, null,
                "Backend Intern", Guid.NewGuid(), data.Period.StartDate, data.Period.EndDate), default));
        await Assert.ThrowsAsync<BadRequestException>(() => f.Service.DecideAsync(application.Id,
            new ApplicationDecisionRequest(ApplicationStatus.Offered, null, null, null, null,
                "Backend Intern", data.Mentor.Id, data.Period.EndDate, data.Period.StartDate), default));

        var customizedPosition = "Backend Intern - .NET";
        var offer = await f.Service.DecideAsync(application.Id,
            new ApplicationDecisionRequest(ApplicationStatus.Offered, null, null, null, null,
                customizedPosition, data.Mentor.Id, data.Period.StartDate, data.Period.EndDate), default);
        Assert.Equal(customizedPosition, offer.OfferPositionTitle);
        Assert.Equal(data.Mentor.Id, offer.OfferMentorUserId);
        Assert.Equal(data.Period.StartDate, offer.OfferStartDate);
        Assert.Equal(data.Period.EndDate, offer.OfferEndDate);

        f.Me.UserId = data.StudentUser.Id;
        f.Me.Role = Role.Student;
        var internshipId = await f.Service.AcceptOfferAsync(application.Id, default);
        var internship = await f.Db.Internships.FirstAsync(i => i.Id == internshipId);
        Assert.Equal(customizedPosition, internship.PositionTitle);
        Assert.Equal(data.Mentor.Id, internship.MentorUserId);
        Assert.Equal(data.Period.StartDate, internship.StartDate);
        Assert.Equal(data.Period.EndDate, internship.EndDate);
    }

    [Fact]
    public async Task Offer_expires_at_the_exact_deadline()
    {
        var f = CreateFixture();
        var data = AddApplicationData(f.Db);
        var application = new JobApplication
        {
            JobPostId = data.Post.Id,
            JobPost = data.Post,
            StudentId = data.StudentUser.Id,
            Student = data.Student,
            CvUrl = data.Student.CvUrl!,
            Status = ApplicationStatus.Offered,
            OfferExpiresAt = f.Clock.GetUtcNow().UtcDateTime
        };
        f.Db.Applications.Add(application);
        await f.Db.SaveChangesAsync();

        await f.Service.ExpireOffersAsync(default);

        Assert.Equal(ApplicationStatus.Expired, application.Status);
    }
}
