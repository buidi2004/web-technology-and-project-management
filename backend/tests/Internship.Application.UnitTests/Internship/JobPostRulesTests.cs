using Internship.Application.Services;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Internship.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.UnitTests.Recruitment;

public class JobPostRulesTests
{
    private sealed record Fixture(
        Infrastructure.Persistence.AppDbContext Db,
        FakeCurrentUser Me,
        FakeTimeProvider Clock,
        Notifier Notifier);

    private static Fixture CreateFixture()
    {
        var db = TestDb.Create();
        var me = new FakeCurrentUser();
        var clock = new FakeTimeProvider(DateTimeOffset.UtcNow);
        return new Fixture(db, me, clock, new Notifier(db, me));
    }

    private static JobPostRequest Request(InternshipPeriod period, InternshipType? type = null) =>
        new(period.Id, "Backend Intern", type ?? period.Type, "CNTT", "Mô tả", "Yêu cầu", "Cao Lãnh",
            WorkMode.Onsite, null, 2, DateTime.UtcNow.AddDays(2));

    [Fact]
    public async Task Creating_post_requires_an_open_period_of_the_same_type()
    {
        var f = CreateFixture();
        var (_, user, _) = TestDb.AddCompany(f.Db, memberRole: CompanyMemberRole.Hr);
        var draftPeriod = TestDb.AddPeriod(f.Db, status: PeriodStatus.Draft);
        var openPeriod = TestDb.AddPeriod(f.Db, InternshipType.Tttn);
        await f.Db.SaveChangesAsync();
        f.Me.UserId = user.Id;
        f.Me.Role = Role.CompanyMember;
        var service = new JobPostService(f.Db, f.Me, f.Notifier, f.Clock);

        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(Request(draftPeriod), default));
        await Assert.ThrowsAsync<BadRequestException>(() =>
            service.CreateAsync(Request(openPeriod, InternshipType.Ttcs), default));
    }

    [Fact]
    public async Task Locked_company_cannot_have_a_pending_post_approved()
    {
        var f = CreateFixture();
        var (company, _, _) = TestDb.AddCompany(f.Db, status: CompanyVerifyStatus.Locked);
        var period = TestDb.AddPeriod(f.Db);
        var post = TestDb.AddJobPost(f.Db, period, company, status: JobPostStatus.PendingApproval);
        await f.Db.SaveChangesAsync();
        f.Me.Role = Role.Admin;
        var service = new JobPostService(f.Db, f.Me, f.Notifier, f.Clock);

        await Assert.ThrowsAsync<ConflictException>(() => service.ApproveAsync(post.Id, default));
        Assert.Equal(JobPostStatus.PendingApproval, post.Status);
    }

    [Fact]
    public async Task Locking_company_closes_drafts_pending_posts_and_visible_posts()
    {
        var f = CreateFixture();
        var (company, _, _) = TestDb.AddCompany(f.Db);
        var period = TestDb.AddPeriod(f.Db);
        var statuses = new[]
        {
            JobPostStatus.Draft,
            JobPostStatus.PendingApproval,
            JobPostStatus.Open,
            JobPostStatus.QuotaReached,
            JobPostStatus.Expired
        };
        var posts = statuses.Select(status => TestDb.AddJobPost(f.Db, period, company, status: status)).ToArray();
        await f.Db.SaveChangesAsync();
        var service = new CompanyService(f.Db, f.Me, f.Notifier, new PasswordHasher(), f.Clock);

        await service.LockAsync(company.Id, "Vi phạm quy chế", default);

        Assert.Equal(
            new[] { JobPostStatus.Closed, JobPostStatus.Closed, JobPostStatus.Closed, JobPostStatus.Closed, JobPostStatus.Expired },
            posts.Select(post => post.Status));
        Assert.Equal(CompanyVerifyStatus.Locked, company.VerifyStatus);
    }
}
