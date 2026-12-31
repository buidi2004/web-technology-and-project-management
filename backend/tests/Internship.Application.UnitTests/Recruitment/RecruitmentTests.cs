using Internship.Application.Services;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Internship.Infrastructure.Identity;
using Internship.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.UnitTests.Recruitment;

public sealed class RecruitmentTests : IDisposable
{
    private readonly AppDbContext db = TestDb.Create();
    private readonly FakeCurrentUser me = new();
    private readonly FakeTimeProvider clock = new();
    private readonly User admin;
    private readonly User hr;
    private readonly StudentProfile sv;
    private readonly Company company;
    private readonly InternshipPeriod period;
    private readonly CompanyService companies;
    private readonly ApplicationService apps;
    private readonly JobPostService jobs;
    private readonly AuthService auth;
    private DateTime Now => clock.GetUtcNow().UtcDateTime;
    private readonly RegisterCompanyRequest Registration = new("1400123456", "DThU", "Đồng Tháp",
        "Trần An", "an@example.org", null, "CNTT", null, "Lê An", "hr@example.org", "Company@2026", "HR");

    public RecruitmentTests()
    {
        admin = new User { Role = Role.Admin, Email = "ad@example.org", Username = "ad" };
        db.Users.Add(admin);
        (company, hr, _) = TestDb.AddCompany(db, memberRole: CompanyMemberRole.Admin);
        (_, sv) = TestDb.AddStudent(db, "SV01");
        var cv = new Attachment { Category = "cv", UploadedByUserId = sv.UserId };
        db.Attachments.Add(cv);
        sv.CvShareConsent = true;
        sv.CvUrl = $"/api/files/{cv.Id}";
        sv.Skills = "C#, SQL";
        period = TestDb.AddPeriod(db);
        db.SaveChanges();
        var notify = new Notifier(db, me);
        companies = new(db, me, notify, new PasswordHasher(), clock);
        auth = new(db, new PasswordHasher(), null!, me, notify, clock);
        var proof = new Attachment { Category = "company", UploadedByUserId = Guid.Empty };
        db.Attachments.Add(proof);
        db.SaveChanges();
        Registration = Registration with { ProofDocumentUrl = $"/api/files/{proof.Id}" };
        jobs = new(db, me, notify, clock);
        apps = new(db, me, notify, new PeriodService(db, notify, clock, me), clock);
        As(hr);
    }

    public void Dispose() => db.Dispose();
    private void As(User u) { me.UserId = u.Id; me.Role = u.Role; }

    private JobPostRequest Post => new(period.Id, "Web Developer", period.Type, "CNTT", "Lập trình Web",
        "C#, SQL", "Đồng Tháp", WorkMode.Remote, "3 triệu", 1, Now.AddDays(6));

    private async Task<ApplicationDto> SubmitAsync(JobPost? post = null)
    {
        As(sv.User);
        post ??= TestDb.AddJobPost(db, period, company);
        await db.SaveChangesAsync();
        return await apps.ApplyAsync(new(post.Id, null, "Em xin ứng tuyển"), default);
    }

    private async Task<ApplicationDto> OfferAsync(JobPost? post = null)
    {
        var app = await SubmitAsync(post);
        As(hr);
        await apps.DecideAsync(app.Id, new(ApplicationStatus.UnderReview, null, null, null, null), default);
        return await apps.DecideAsync(app.Id, new(ApplicationStatus.Offered, null, null, null, null), default);
    }

    [Theory]
    [InlineData("1400123456")]
    [InlineData("1400123456001")]
    public async Task Register_creates_pending_owner_and_verification_activates_it(string tax)
    {
        var id = await auth.RegisterCompanyAsync(Registration with { TaxCode = tax }, default);
        var owner = await db.CompanyMembers.Include(m => m.User).SingleAsync(m => m.CompanyId == id);
        Assert.Equal(CompanyMemberRole.Admin, owner.MemberRole);
        Assert.Equal(UserStatus.PendingVerification, owner.User.Status);
        As(admin);
        var verified = await companies.VerifyAsync(id, new(true, null), default);
        Assert.Equal(CompanyVerifyStatus.Verified, verified.VerifyStatus);
        Assert.Equal(UserStatus.Active, owner.User.Status);
        Assert.Equal(admin.Id, owner.Company.VerifiedByUserId);
        Assert.Contains(db.AuditLogs, a => a.Action == "VerifyCompany");
        Assert.Contains(db.Notifications, n => n.Type == "CompanyVerified");
    }

    [Fact]
    public async Task Only_rejected_owner_can_replace_proof_and_must_wait_for_approval()
    {
        var id = await auth.RegisterCompanyAsync(Registration, default);
        var login = new LoginRequest(Registration.Email, Registration.Password);
        var proof = new Attachment { Category = "company", UploadedByUserId = Guid.Empty };
        db.Attachments.Add(proof);
        await db.SaveChangesAsync();
        var req = new ResubmitCompanyRequest(login.Identifier, login.Password, $"/api/files/{proof.Id}");
        await Assert.ThrowsAsync<ConflictException>(() => auth.ResubmitCompanyAsync(req, default));
        As(admin);
        await companies.VerifyAsync(id, new(false, "Thiếu dấu"), default);
        var owner = await db.CompanyMembers.Include(m => m.User).SingleAsync(m => m.CompanyId == id);
        Assert.Equal("Thiếu dấu", (await auth.CompanyReviewAsync(login, default)).Note);
        await Assert.ThrowsAsync<UnauthorizedException>(() => auth.ResubmitCompanyAsync(req with { Password = "wrong" }, default));
        await Assert.ThrowsAsync<BadRequestException>(() => auth.ResubmitCompanyAsync(req with { ProofDocumentUrl = Registration.ProofDocumentUrl! }, default));
        Assert.Equal(CompanyVerifyStatus.Pending, (await auth.ResubmitCompanyAsync(req, default)).Status);
        Assert.Equal(owner.UserId, proof.UploadedByUserId);
        Assert.Equal(req.ProofDocumentUrl, owner.Company.ProofDocumentUrl);
        Assert.Null(owner.Company.VerifiedAt);
        Assert.Null(owner.Company.VerifiedByUserId);
        Assert.Null(owner.Company.VerifyNote);
        Assert.Contains(db.AuditLogs, a => a.Action == "ResubmitCompany" && a.ActorUserId == owner.UserId);
        Assert.Contains(db.Notifications, n => n.Type == "CompanyResubmitted");
        await Assert.ThrowsAsync<ForbiddenException>(() => auth.LoginAsync(login, default));
        await Assert.ThrowsAsync<ConflictException>(() => auth.ResubmitCompanyAsync(req, default));
        await companies.VerifyAsync(id, new(true, null), default);
        Assert.Equal(UserStatus.Active, owner.User.Status);
        await Assert.ThrowsAsync<ForbiddenException>(() => auth.CompanyReviewAsync(login, default));
    }

    [Fact]
    public async Task Search_orders_and_filters_the_entire_catalog_beyond_500_jobs()
    {
        for (var i = 0; i < 501; i++)
        {
            var p = TestDb.AddJobPost(db, period, company);
            p.Title = $"Job {i:D3}";
            p.Major = i == 500 ? "Robotics" : "CNTT";
            p.Deadline = Now.AddDays(502 - i);
            p.Quota = i + 1;
        }
        await db.SaveChangesAsync();
        var filter = new JobPostFilter(null, null, null, null, null, null, Sort: "title");
        var last = await jobs.SearchPublicAsync(filter, 21, 25, default);
        Assert.Equal(501, last.Total);
        Assert.Equal("Job 500", Assert.Single(last.Items).Title);
        Assert.Contains("Robotics", await jobs.PublicMajorsAsync(default));
        foreach (var sort in new[] { "deadline", "quota" })
            Assert.Equal("Job 500", Assert.Single((await jobs.SearchPublicAsync(filter with { Sort = sort }, 1, 1, default)).Items).Title);
        Assert.Equal(1, (await jobs.SearchPublicAsync(filter with { Q = "Robotics" }, 1, 24, default)).Total);
    }

    [Theory]
    [InlineData("")]
    [InlineData("123456789")]
    [InlineData("1400123456ABC")]
    [InlineData("14001234561")]
    public async Task Invalid_tax_number_is_rejected(string tax)
    {
        await Assert.ThrowsAsync<BadRequestException>(() => auth.RegisterCompanyAsync(Registration with { TaxCode = tax }, default));
        Assert.Single(db.Companies);
    }

    [Fact]
    public async Task Tax_and_account_email_are_unique()
    {
        await auth.RegisterCompanyAsync(Registration, default);
        await Assert.ThrowsAsync<ConflictException>(() => auth.RegisterCompanyAsync(Registration with { Email = "other@example.org" }, default));
        await Assert.ThrowsAsync<ConflictException>(() => auth.RegisterCompanyAsync(Registration with { TaxCode = "1234567890", Email = " HR@EXAMPLE.ORG " }, default));
    }

    [Fact]
    public async Task Proof_is_owned_and_redacted_outside_company()
    {
        var proof = new Attachment { Category = "company", UploadedByUserId = hr.Id };
        db.Attachments.Add(proof);
        await db.SaveChangesAsync();
        var url = $"/api/files/{proof.Id}";
        var result = await companies.UpdateMineAsync(new("Cao Lãnh", null, null, null, null, null, url), default);
        Assert.Equal(url, result.ProofDocumentUrl);
        Assert.Equal(CompanyVerifyStatus.Verified, result.VerifyStatus);
        As(sv.User);
        Assert.Null((await companies.GetAsync(company.Id, default)).ProofDocumentUrl);
        await Assert.ThrowsAsync<ForbiddenException>(() => companies.ListAsync(null, null, 1, 10, default));
    }

    [Fact]
    public async Task Only_owner_can_add_members_and_mentor_cannot_recruit()
    {
        var app = await SubmitAsync();
        As(hr);
        var request = new InviteMemberRequest("Mentor", "mentor@example.org", "Secret@2026", CompanyMemberRole.Mentor, null);
        var mentor = await companies.InviteMemberAsync(request, default);
        Assert.Equal(2, (await companies.MembersAsync(default)).Count);
        me.UserId = mentor.UserId;
        await Assert.ThrowsAsync<ForbiddenException>(() => companies.InviteMemberAsync(request, default));
        await Assert.ThrowsAsync<ForbiddenException>(() => jobs.CreateAsync(Post, default));
        await Assert.ThrowsAsync<ForbiddenException>(() => apps.DecideAsync(app.Id, new(ApplicationStatus.UnderReview, null, null, null, null), default));
    }

    [Theory]
    [InlineData(CompanyVerifyStatus.Pending)]
    [InlineData(CompanyVerifyStatus.Locked)]
    [InlineData(CompanyVerifyStatus.Rejected)]
    public async Task BR04_check_at_submission_and_approval(CompanyVerifyStatus status)
    {
        var draft = await jobs.CreateAsync(Post, default);
        company.VerifyStatus = status;
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<ForbiddenException>(() => jobs.SubmitAsync(draft.Id, default));
        db.JobPosts.Single().Status = JobPostStatus.PendingApproval;
        await db.SaveChangesAsync();
        As(admin);
        await Assert.ThrowsAsync<ConflictException>(() => jobs.ApproveAsync(draft.Id, default));
        Assert.Empty((await jobs.SearchPublicAsync(new(null, null, null, null, null, null), 1, 5, default)).Items);
    }

    [Fact]
    public async Task BR04_lock_stops_pending_posts_decisions_and_acceptance()
    {
        var offer = await OfferAsync();
        var draft = await jobs.CreateAsync(Post, default);
        await jobs.SubmitAsync(draft.Id, default);
        As(admin);
        await Assert.ThrowsAsync<BadRequestException>(() => companies.LockAsync(company.Id, " ", default));
        await companies.LockAsync(company.Id, "Sai thông tin", default);
        Assert.All(db.JobPosts, j => Assert.Equal(JobPostStatus.Closed, j.Status));
        Assert.Contains(db.AuditLogs, a => a.Action == "LockCompany");
        As(hr);
        await Assert.ThrowsAsync<ForbiddenException>(() => apps.ListForCompanyAsync(null, null, null, null, default));
        As(sv.User);
        await Assert.ThrowsAsync<ConflictException>(() => apps.AcceptOfferAsync(offer.Id, default));
        Assert.Empty(db.Internships);
    }

    [Fact]
    public async Task Review_cycle_sends_edits_back_to_admin_and_close_hides_job()
    {
        var draft = await jobs.CreateAsync(Post, default);
        await jobs.SubmitAsync(draft.Id, default);
        As(admin);
        await Assert.ThrowsAsync<BadRequestException>(() => jobs.RejectAsync(draft.Id, new(""), default));
        await jobs.RejectAsync(draft.Id, new("Sửa địa điểm"), default);
        As(hr);
        Assert.Equal(JobPostStatus.Draft, (await jobs.UpdateAsync(draft.Id, Post, default)).Status);
        await jobs.SubmitAsync(draft.Id, default);
        As(admin);
        await jobs.ApproveAsync(draft.Id, default);
        As(hr);
        Assert.Equal(JobPostStatus.PendingApproval, (await jobs.UpdateAsync(draft.Id, Post with { Location = "Sa Đéc" }, default)).Status);
        Assert.Single(await jobs.ListPendingAsync(default));
        As(admin);
        await jobs.ApproveAsync(draft.Id, default);
        var filter = new JobPostFilter("Web", "CNTT", "Sa Đéc", WorkMode.Remote, period.Type, period.Id, company.Id);
        Assert.Single((await jobs.SearchPublicAsync(filter, 1, 5, default)).Items);
        As(hr);
        await jobs.CloseAsync(draft.Id, default);
        As(sv.User);
        await Assert.ThrowsAsync<NotFoundException>(() => jobs.GetAsync(draft.Id, default));
        Assert.Empty((await jobs.SearchPublicAsync(filter, 1, 5, default)).Items);
    }

    [Fact]
    public async Task Clone_expired_post_into_open_period_resets_quota_and_moderation()
    {
        var old = TestDb.AddJobPost(db, period, company, 3, 2, deadline: Now.AddDays(-1));
        await db.SaveChangesAsync();
        await jobs.ExpireAsync(default);
        Assert.Equal(JobPostStatus.Expired, old.Status);
        period.Status = PeriodStatus.Closed;
        var next = TestDb.AddPeriod(db, InternshipType.Ttcs);
        await db.SaveChangesAsync();
        var copy = await jobs.CloneAsync(old.Id, default, next.Id);
        Assert.Equal(JobPostStatus.Draft, copy.Status);
        Assert.Equal(0, copy.AcceptedCount);
        Assert.Equal(next.Id, copy.PeriodId);
        Assert.True(copy.Deadline > Now);
    }

    [Theory]
    [InlineData(PeriodStatus.Closed)]
    [InlineData(PeriodStatus.Draft)]
    public async Task Creation_requires_open_period(PeriodStatus status)
    {
        period.Status = status;
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<ConflictException>(() => jobs.CreateAsync(Post, default));
    }

    [Fact]
    public async Task Foreign_employer_and_student_cannot_read_or_change_application()
    {
        var app = await SubmitAsync();
        var (_, outsider, _) = TestDb.AddCompany(db, taxCode: "1400123459", memberRole: CompanyMemberRole.Hr);
        var (other, _) = TestDb.AddStudent(db, "SV02");
        await db.SaveChangesAsync();
        As(outsider);
        Assert.Empty(await apps.ListForCompanyAsync(null, null, null, null, default));
        await Assert.ThrowsAsync<NotFoundException>(() => jobs.UpdateAsync(app.JobPostId, Post, default));
        await Assert.ThrowsAsync<NotFoundException>(() => apps.DecideAsync(app.Id, new(ApplicationStatus.UnderReview, null, null, null, null), default));
        As(other);
        await Assert.ThrowsAsync<NotFoundException>(() => apps.WithdrawAsync(app.Id, default));
        await Assert.ThrowsAsync<NotFoundException>(() => apps.AcceptOfferAsync(app.Id, default));
    }

    [Fact]
    public async Task Check_consent_eligibility_and_file_ownership()
    {
        var job = TestDb.AddJobPost(db, period, company);
        sv.CvShareConsent = false;
        await Assert.ThrowsAsync<BadRequestException>(() => SubmitAsync(job));
        sv.CvShareConsent = true;
        sv.Credits = 0;
        await Assert.ThrowsAsync<BadRequestException>(() => SubmitAsync(job));
        sv.Credits = 118;
        await db.SaveChangesAsync();
        var forged = "/api/files/" + Guid.NewGuid();
        await Assert.ThrowsAsync<BadRequestException>(() => apps.ApplyAsync(new(job.Id, forged, null), default));
        Assert.Empty(db.Applications);
    }

    [Fact]
    public async Task BR05_BR25_all_four_active_states_count_withdraw_allows_resubmission()
    {
        var offer = await OfferAsync();
        var review = await SubmitAsync();
        var interview = await SubmitAsync();
        As(hr);
        foreach (var id in new[] { review.Id, interview.Id })
            await apps.DecideAsync(id, new(ApplicationStatus.UnderReview, null, null, null, null), default);
        await apps.DecideAsync(interview.Id, new(ApplicationStatus.Interview, Now.AddHours(3), "A1", "CV", null), default);
        var sent = await SubmitAsync();
        await SubmitAsync();
        await Assert.ThrowsAsync<ConflictException>(() => SubmitAsync());
        await Assert.ThrowsAsync<ConflictException>(() => apps.ApplyAsync(new(sent.JobPostId, null, null), default));
        await apps.WithdrawAsync(interview.Id, default);
        var resubmitted = await apps.ApplyAsync(new(interview.JobPostId, null, "Gửi lại"), default);
        Assert.Equal(ApplicationStatus.Sent, resubmitted.Status);
        Assert.Null(resubmitted.InterviewAt);
        Assert.Null(resubmitted.InterviewNote);
        Assert.Equal(5, db.Applications.Count());
        await apps.DeclineOfferAsync(offer.Id, default, "Trùng lịch học");
        Assert.Equal("Trùng lịch học", db.Applications.Single(x => x.Id == offer.Id).RejectionReason);
        Assert.Contains(db.Notifications, n => n.Type == "OfferDeclined");
        await SubmitAsync();
    }

    [Fact]
    public async Task Period_overrides_max_active_and_expiry_days()
    {
        period.SetConfig(new PeriodConfig { MaxApplicationsPerStudent = 1, OfferExpiryDays = 2 });
        var offer = await OfferAsync();
        Assert.Equal(Now.AddDays(2), offer.OfferExpiresAt);
        await Assert.ThrowsAsync<ConflictException>(() => SubmitAsync());
        clock.Advance(TimeSpan.FromDays(2) + TimeSpan.FromTicks(1));
        await SubmitAsync();
        Assert.Equal(ApplicationStatus.Expired, db.Applications.Single(a => a.Id == offer.Id).Status);
    }

    [Fact]
    public async Task Decisions_require_legal_transitions_interview_details_and_reason()
    {
        var sent = await SubmitAsync();
        As(hr);
        await Assert.ThrowsAsync<ConflictException>(() => apps.DecideAsync(sent.Id, new(ApplicationStatus.Offered, null, null, null, null), default));
        await apps.DecideAsync(sent.Id, new(ApplicationStatus.UnderReview, null, null, null, null), default);
        await Assert.ThrowsAsync<BadRequestException>(() => apps.DecideAsync(sent.Id, new(ApplicationStatus.Interview, Now.AddHours(-1), "A", null, null), default));
        await Assert.ThrowsAsync<BadRequestException>(() => apps.DecideAsync(sent.Id, new(ApplicationStatus.Interview, Now.AddHours(1), null, null, null), default));
        await apps.DecideAsync(sent.Id, new(ApplicationStatus.Interview, Now.AddHours(1), "A", null, null), default);
        Assert.Contains(db.Notifications, n => n.Type == "InterviewScheduled");
        Assert.Single(await apps.ListForCompanyAsync(sent.JobPostId, ApplicationStatus.Interview, "CNTT", "SQL", default));
        Assert.Empty(await apps.ListForCompanyAsync(null, null, "Kinh tế", null, default));
        await Assert.ThrowsAsync<BadRequestException>(() => apps.DecideAsync(sent.Id, new(ApplicationStatus.Rejected, null, null, null, null), default));
        await apps.DecideAsync(sent.Id, new(ApplicationStatus.Rejected, null, null, null, "Thiếu hồ sơ"), default);
        Assert.Equal("Thiếu hồ sơ", db.Applications.Single().RejectionReason);
    }

    [Fact]
    public async Task BR06_BR07_accept_at_exact_boundary_once_and_withdraw_the_others()
    {
        var offer = await OfferAsync();
        await OfferAsync();
        await SubmitAsync();
        Assert.Equal(Now.AddHours(72), offer.OfferExpiresAt);
        clock.Advance(TimeSpan.FromHours(72));
        var id = await apps.AcceptOfferAsync(offer.Id, default);
        Assert.Equal(2, db.Applications.Count(x => x.Status == ApplicationStatus.Withdrawn));
        var internship = Assert.Single(db.Internships);
        Assert.Equal(id, internship.Id);
        Assert.Equal(offer.Id, internship.ApplicationId);
        Assert.Equal(InternshipSource.SystemOffer, internship.Source);
        Assert.Equal(InternshipStatus.Pending, internship.Status);
        await Assert.ThrowsAsync<ConflictException>(() => apps.AcceptOfferAsync(offer.Id, default));
        await Assert.ThrowsAsync<ConflictException>(() => apps.WithdrawAsync(offer.Id, default));
        Assert.Single(db.Internships);
        Assert.Contains(db.Notifications, n => n.Type == "OfferSent");
        Assert.Contains(db.Notifications, n => n.Type == "OfferAccepted");
    }

    [Fact]
    public async Task BR07_expiry_is_idempotent_and_never_takes_quota()
    {
        var offer = await OfferAsync();
        clock.Advance(TimeSpan.FromHours(72) + TimeSpan.FromSeconds(1));
        As(sv.User);
        await Assert.ThrowsAsync<ConflictException>(() => apps.AcceptOfferAsync(offer.Id, default));
        await apps.ExpireOffersAsync(default);
        await Assert.ThrowsAsync<ConflictException>(() => apps.DeclineOfferAsync(offer.Id, default));
        Assert.Equal(ApplicationStatus.Expired, db.Applications.Single().Status);
        Assert.Single(db.Notifications, n => n.Type == "OfferExpired");
        Assert.Equal(0, db.JobPosts.Single().AcceptedCount);
        Assert.Empty(db.Internships);
    }

    [Fact]
    public async Task BR08_full_post_never_creates_second_internship()
    {
        var offer = await OfferAsync();
        var job = db.JobPosts.Single();
        job.AcceptedCount = job.Quota;
        job.Status = JobPostStatus.QuotaReached;
        await db.SaveChangesAsync();
        As(sv.User);
        await Assert.ThrowsAsync<ConflictException>(() => apps.AcceptOfferAsync(offer.Id, default));
        Assert.Equal(1, job.AcceptedCount);
        Assert.Empty(db.Internships);
        Assert.Equal(ApplicationStatus.Offered, db.Applications.Single().Status);
    }

    [Fact]
    public async Task Apply_is_rejected_when_job_type_does_not_match_period()
    {
        var post = TestDb.AddJobPost(db, period, company);
        post.InternshipType = period.Type == InternshipType.Tttn ? InternshipType.Ttcs : InternshipType.Tttn;
        await db.SaveChangesAsync();
        As(sv.User);
        await Assert.ThrowsAsync<ConflictException>(() => apps.ApplyAsync(new(post.Id, null, null), default));
    }

    [Fact]
    public async Task Offer_terms_are_validated_and_transferred_to_internship()
    {
        As(hr);
        var mentor = await companies.InviteMemberAsync(
            new("Nguyễn Mentor", "mentor-offer@example.org", "Secret@2026", CompanyMemberRole.Mentor, "Tech Lead"), default);
        var app = await SubmitAsync();
        As(hr);
        await apps.DecideAsync(app.Id, new(ApplicationStatus.UnderReview, null, null, null, null), default);

        await Assert.ThrowsAsync<BadRequestException>(() => apps.DecideAsync(app.Id,
            new(ApplicationStatus.Offered, null, null, null, null, "Backend Intern", Guid.NewGuid(), period.StartDate, period.EndDate), default));
        await Assert.ThrowsAsync<BadRequestException>(() => apps.DecideAsync(app.Id,
            new(ApplicationStatus.Offered, null, null, null, null, "Backend Intern", mentor.UserId, period.EndDate, period.StartDate), default));
        await Assert.ThrowsAsync<BadRequestException>(() => apps.DecideAsync(app.Id,
            new(ApplicationStatus.Offered, null, null, null, null, "Backend Intern", mentor.UserId, period.StartDate.AddDays(-5), period.EndDate), default));
        await Assert.ThrowsAsync<BadRequestException>(() => apps.DecideAsync(app.Id,
            new(ApplicationStatus.Offered, null, null, null, null, "Backend Intern", mentor.UserId, period.StartDate, null), default));
        // Mốc +07:00 đầu ngày StartDate quy đổi UTC sang ngày hôm trước -> bị chặn
        var offsetStart = new DateTimeOffset(DateTime.SpecifyKind(period.StartDate.Date, DateTimeKind.Unspecified), TimeSpan.FromHours(7)).LocalDateTime;
        await Assert.ThrowsAsync<BadRequestException>(() => apps.DecideAsync(app.Id,
            new(ApplicationStatus.Offered, null, null, null, null, "Backend Intern", mentor.UserId, offsetStart, period.EndDate), default));

        var offer = await apps.DecideAsync(app.Id,
            new(ApplicationStatus.Offered, null, null, null, null, "Backend Intern - .NET", mentor.UserId, period.StartDate, period.EndDate), default);
        Assert.Equal("Backend Intern - .NET", offer.OfferPositionTitle);
        Assert.Equal(mentor.UserId, offer.OfferMentorUserId);
        Assert.Equal("Nguyễn Mentor", offer.OfferMentorName);
        Assert.Equal(period.StartDate, offer.OfferStartDate);
        Assert.Equal(period.EndDate, offer.OfferEndDate);

        // Nếu Mentor bị khóa sau khi gửi Offer -> chặn chấp nhận (409)
        var mentorUser = await db.Users.SingleAsync(u => u.Id == mentor.UserId);
        mentorUser.Status = UserStatus.Locked;
        await db.SaveChangesAsync();
        As(sv.User);
        await Assert.ThrowsAsync<ConflictException>(() => apps.AcceptOfferAsync(app.Id, default));
        mentorUser.Status = UserStatus.Active;
        await db.SaveChangesAsync();

        As(sv.User);
        var internshipId = await apps.AcceptOfferAsync(app.Id, default);
        var internship = await db.Internships.SingleAsync(i => i.Id == internshipId);
        Assert.Equal("Backend Intern - .NET", internship.PositionTitle);
        Assert.Equal(mentor.UserId, internship.MentorUserId);
        Assert.Equal("Nguyễn Mentor", internship.MentorName);
        Assert.Equal("mentor-offer@example.org", internship.MentorEmail);
        Assert.Equal(period.StartDate, internship.StartDate);
        Assert.Equal(period.EndDate, internship.EndDate);
    }

    [Fact]
    public async Task Locking_company_closes_draft_pending_open_and_quota_posts()
    {
        var statuses = new[]
        {
            JobPostStatus.Draft,
            JobPostStatus.PendingApproval,
            JobPostStatus.Open,
            JobPostStatus.QuotaReached,
            JobPostStatus.Expired
        };
        var posts = statuses.Select(s => TestDb.AddJobPost(db, period, company, status: s)).ToArray();
        await db.SaveChangesAsync();
        As(admin);
        await companies.LockAsync(company.Id, "Vi phạm quy chế", default);
        Assert.Equal(
            new[] { JobPostStatus.Closed, JobPostStatus.Closed, JobPostStatus.Closed, JobPostStatus.Closed, JobPostStatus.Expired },
            posts.Select(p => p.Status));
    }
}
