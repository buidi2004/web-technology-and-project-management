using System.Data;
using System.Linq.Expressions;
using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using InternshipEntity = Internship.Domain.Entities.Internship;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using JobApplication = Internship.Domain.Entities.Application;

namespace Internship.Application.Services;

public sealed record ApplyRequest(Guid JobPostId, string? CvUrl, string? CoverLetter);
public sealed record ApplicationDto(Guid Id, Guid JobPostId, string JobTitle, string CompanyName, Guid StudentId, string StudentName,
    string StudentCode, string Major, int Credits, string? Skills, string CvUrl, string? CoverLetter, ApplicationStatus Status,
    DateTime? InterviewAt, string? InterviewLocation, string? InterviewNote, DateTime? OfferExpiresAt,
    string? OfferPositionTitle, Guid? OfferMentorUserId, string? OfferMentorName, DateTime? OfferStartDate, DateTime? OfferEndDate,
    string? RejectionReason, DateTime CreatedAt);
public sealed record ApplicationDecisionRequest(ApplicationStatus Status, DateTime? InterviewAt, string? InterviewLocation,
    string? InterviewNote, string? Reason, string? OfferPositionTitle = null, Guid? OfferMentorUserId = null,
    DateTime? OfferStartDate = null, DateTime? OfferEndDate = null);

public sealed class ApplicationService(IAppDbContext db, ICurrentUserService me, Notifier notifier, PeriodService periods,
    TimeProvider clock)
{
    private static readonly ApplicationStatus[] Active =
        [ApplicationStatus.Sent, ApplicationStatus.UnderReview, ApplicationStatus.Interview, ApplicationStatus.Offered];

    /// <summary>Chiếu thẳng ra DTO trong SQL để danh sách không phải nạp cả entity + navigation.</summary>
    private static readonly Expression<Func<JobApplication, ApplicationDto>> Projection = a => new ApplicationDto(
        a.Id, a.JobPostId, a.JobPost.Title, a.JobPost.Company.Name, a.StudentId, a.Student.User.FullName,
        a.Student.StudentCode, a.Student.Major, a.Student.Credits, a.Student.Skills, a.CvUrl, a.CoverLetter,
        a.Status, a.InterviewAt, a.InterviewLocation, a.InterviewNote, a.OfferExpiresAt, a.OfferPositionTitle,
        a.OfferMentorUserId, a.OfferMentorName, a.OfferStartDate, a.OfferEndDate, a.RejectionReason, a.CreatedAt);

    private static ApplicationDto ToDto(JobApplication a, bool showCv = true) => new(a.Id, a.JobPostId, a.JobPost.Title, a.JobPost.Company.Name,
        a.StudentId, a.Student.User.FullName, a.Student.StudentCode, a.Student.Major, a.Student.Credits, a.Student.Skills,
        showCv ? a.CvUrl : "", a.CoverLetter, a.Status, a.InterviewAt, a.InterviewLocation, a.InterviewNote, a.OfferExpiresAt,
        a.OfferPositionTitle, a.OfferMentorUserId, a.OfferMentorName, a.OfferStartDate, a.OfferEndDate, a.RejectionReason, a.CreatedAt);

    private IQueryable<JobApplication> Full() => db.Applications.Include(a => a.JobPost).ThenInclude(p => p.Company)
        .Include(a => a.JobPost).ThenInclude(p => p.Period)
        .Include(a => a.Student).ThenInclude(s => s.User);

    /// <summary>UC-SV-02.</summary>
    public async Task<ApplicationDto> ApplyAsync(ApplyRequest r, CancellationToken ct)
    {
        var sid = me.GetRequiredUserId();
        var student = Guard.Found(await db.Students.FirstOrDefaultAsync(s => s.UserId == sid, ct), "Hồ sơ sinh viên");
        var post = Guard.Found(await db.JobPosts.Include(p => p.Period).FirstOrDefaultAsync(p => p.Id == r.JobPostId, ct), "Tin tuyển dụng");
        var now = clock.GetUtcNow().UtcDateTime;

        if (post.Status != JobPostStatus.Open || post.Deadline < now) throw new ConflictException("Tin đã đóng hoặc hết hạn");
        if (post.AcceptedCount >= post.Quota) throw new ConflictException("Tin đã đủ chỉ tiêu");
        if (post.Period.Status != PeriodStatus.Open) throw new ConflictException("Đợt thực tập không còn mở");
        if (post.InternshipType != post.Period.Type) throw new ConflictException("Loại tin không khớp loại đợt thực tập");
        if (!student.CvShareConsent) throw new BadRequestException("Bạn cần đồng ý chia sẻ CV cho doanh nghiệp trước khi ứng tuyển");
        var cv = r.CvUrl ?? student.CvUrl;
        Guard.Require(!string.IsNullOrWhiteSpace(cv), "Hồ sơ chưa có CV");

        var elig = await periods.CheckEligibilityAsync(sid, post.PeriodId, ct);
        var blocking = elig.Reasons.Where(x => !x.StartsWith("Đã có đăng ký")).ToList();
        if (blocking.Count > 0) throw new BadRequestException("Không đủ điều kiện: " + string.Join("; ", blocking));
        if (elig.Reasons.Any(x => x.StartsWith("Đã có đăng ký"))) throw new ConflictException("Bạn đã có đăng ký thực tập hiệu lực trong đợt này");

        await using var transaction = await db.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        await db.LockStudentApplicationsAsync(sid, ct);
        if (await db.Applications.AnyAsync(a => a.JobPostId == post.Id && a.StudentId == sid &&
                Active.Contains(a.Status) &&
                (a.Status != ApplicationStatus.Offered || !a.OfferExpiresAt.HasValue || a.OfferExpiresAt > now), ct))
            throw new ConflictException("Bạn đã ứng tuyển tin này");
        var max = post.Period.GetConfig().MaxApplicationsPerStudent;
        if (await db.Applications.CountAsync(a => a.StudentId == sid && Active.Contains(a.Status) &&
                (a.Status != ApplicationStatus.Offered || !a.OfferExpiresAt.HasValue || a.OfferExpiresAt > now), ct) >= max)
            throw new ConflictException($"Bạn chỉ được có tối đa {max} đơn ứng tuyển đang xử lý (BR-05)");

        var app = new JobApplication { JobPostId = post.Id, StudentId = sid, CvUrl = cv!, CoverLetter = r.CoverLetter };
        db.Applications.Add(app);
        await notifier.NotifyCompanyAsync(post.CompanyId, "Có đơn ứng tuyển mới", $"{post.Title}", "ApplicationSubmitted", app.Id.ToString(), ct);
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return ToDto(await Full().FirstAsync(a => a.Id == app.Id, ct));
    }

    public async Task<IReadOnlyList<ApplicationDto>> ListMineAsync(CancellationToken ct)
    {
        await ExpireOffersAsync(ct);
        var sid = me.GetRequiredUserId();
        return await db.Applications.AsNoTracking()
            .Where(a => a.StudentId == sid)
            .OrderByDescending(a => a.CreatedAt)
            .Select(Projection)
            .ToListAsync(ct);
    }

    /// <summary>NTD-05: chỉ ứng viên của tin thuộc doanh nghiệp mình (US-NTD-01).</summary>
    public async Task<IReadOnlyList<ApplicationDto>> ListForCompanyAsync(Guid? jobPostId, ApplicationStatus? status, string? major, string? skill, CancellationToken ct)
    {
        await ExpireOffersAsync(ct);
        var cid = await notifier.CompanyIdOfAsync(me.GetRequiredUserId(), ct) ?? throw new ForbiddenException("Bạn không thuộc doanh nghiệp nào");
        await RequireVerifiedCompanyAsync(cid, ct);
        var q = db.Applications.AsNoTracking().Where(a => a.JobPost.CompanyId == cid);
        if (jobPostId.HasValue) q = q.Where(a => a.JobPostId == jobPostId);
        if (status.HasValue) q = q.Where(a => a.Status == status);
        if (!string.IsNullOrWhiteSpace(major)) q = q.Where(a => a.Student.Major.Contains(major));
        if (!string.IsNullOrWhiteSpace(skill)) q = q.Where(a => a.Student.Skills != null && a.Student.Skills.Contains(skill));
        return await q.OrderByDescending(a => a.CreatedAt).Select(Projection).ToListAsync(ct);
    }

    public async Task<ApplicationDto> DecideAsync(Guid id, ApplicationDecisionRequest r, CancellationToken ct)
    {
        var cid = await notifier.CompanyIdOfAsync(me.GetRequiredUserId(), ct) ?? throw new ForbiddenException("Bạn không thuộc doanh nghiệp nào");
        await RequireVerifiedCompanyAsync(cid, ct);
        var a = Guard.Found(await Full().FirstOrDefaultAsync(x => x.Id == id && x.JobPost.CompanyId == cid, ct), "Đơn ứng tuyển");
        var allowed = (a.Status, r.Status) switch
        {
            (ApplicationStatus.Sent, ApplicationStatus.UnderReview) => true,
            (ApplicationStatus.Sent or ApplicationStatus.UnderReview, ApplicationStatus.Rejected) => true,
            (ApplicationStatus.UnderReview, ApplicationStatus.Interview or ApplicationStatus.Offered) => true,
            (ApplicationStatus.Interview, ApplicationStatus.Offered or ApplicationStatus.Rejected) => true,
            _ => false
        };
        if (!allowed) throw new ConflictException($"Không thể chuyển đơn từ {a.Status} sang {r.Status}");
        var now = clock.GetUtcNow().UtcDateTime;

        switch (r.Status)
        {
            case ApplicationStatus.Interview:
                Guard.Require(r.InterviewAt is not null, "Cần nhập thời gian phỏng vấn");
                a.InterviewAt = r.InterviewAt!.Value.ToUniversalTime(); a.InterviewLocation = r.InterviewLocation; a.InterviewNote = r.InterviewNote;
                break;
            case ApplicationStatus.Offered:
                if (a.JobPost.AcceptedCount >= a.JobPost.Quota) throw new ConflictException("Tin đã đủ chỉ tiêu");
                var positionTitle = r.OfferPositionTitle?.Trim() ?? "";
                Guard.Require(positionTitle.Length > 0, "Cần nhập vị trí trong Offer");
                Guard.Require(positionTitle.Length <= 200, "Vị trí trong Offer không được vượt quá 200 ký tự");
                var mentorId = r.OfferMentorUserId ?? throw new BadRequestException("Cần chọn Mentor trong Offer");
                if (r.OfferStartDate is not { } offerStart || r.OfferEndDate is not { } offerEnd)
                    throw new BadRequestException("Cần nhập ngày bắt đầu và kết thúc trong Offer");
                Guard.Require(offerStart <= offerEnd, "Ngày kết thúc phải từ ngày bắt đầu trở đi");
                Guard.Require(offerStart.Date >= a.JobPost.Period.StartDate.Date &&
                    offerEnd.Date <= a.JobPost.Period.EndDate.Date,
                    "Thời gian Offer phải nằm trong thời gian của đợt thực tập");
                var mentor = await db.CompanyMembers.Include(m => m.User).FirstOrDefaultAsync(m =>
                    m.UserId == mentorId && m.CompanyId == a.JobPost.CompanyId &&
                    m.MemberRole == CompanyMemberRole.Mentor, ct);
                if (mentor is null) throw new BadRequestException("Mentor phải thuộc doanh nghiệp này");
                var days = (await db.Periods.FindAsync([a.JobPost.PeriodId], ct))!.GetConfig().OfferExpiryDays;
                a.OfferedAt = now; a.OfferExpiresAt = now.AddDays(days);
                a.OfferPositionTitle = positionTitle;
                a.OfferMentorUserId = mentor.UserId;
                a.OfferMentorName = mentor.User.FullName;
                a.OfferStartDate = offerStart.ToUniversalTime();
                a.OfferEndDate = offerEnd.ToUniversalTime();
                break;
            case ApplicationStatus.Rejected:
                Guard.Require(!string.IsNullOrWhiteSpace(r.Reason), "Phải nhập lý do từ chối");
                a.RejectionReason = r.Reason;
                break;
        }
        a.Status = r.Status;
        a.UpdatedAt = now;
        var msg = r.Status switch
        {
            ApplicationStatus.Offered => $"{a.JobPost.Company.Name} gửi đề nghị nhận thực tập vị trí {a.OfferPositionTitle}. Vui lòng phản hồi trước {a.OfferExpiresAt:dd/MM/yyyy HH:mm} UTC.",
            ApplicationStatus.Interview => $"Lịch phỏng vấn: {a.InterviewAt:dd/MM/yyyy HH:mm} UTC tại {a.InterviewLocation}",
            ApplicationStatus.Rejected => $"Đơn bị từ chối: {r.Reason}",
            _ => "Đơn của bạn đang được xem xét"
        };
        var eventType = r.Status switch
        {
            ApplicationStatus.Offered => "OfferSent",
            ApplicationStatus.Interview => "InterviewScheduled",
            _ => "ApplicationStatus"
        };
        notifier.Notify(a.StudentId, "Cập nhật đơn ứng tuyển", msg, eventType, a.Id.ToString());
        await db.SaveChangesAsync(ct);
        return ToDto(a);
    }

    public async Task WithdrawAsync(Guid id, CancellationToken ct)
    {
        var sid = me.GetRequiredUserId();
        var a = Guard.Found(await db.Applications.FirstOrDefaultAsync(x => x.Id == id && x.StudentId == sid, ct), "Đơn ứng tuyển");
        if (!Active.Contains(a.Status)) throw new ConflictException("Đơn không còn ở trạng thái có thể rút");
        a.Status = ApplicationStatus.Withdrawn;
        a.RespondedAt = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
    }

    /// <summary>UC-SV: xác nhận đề nghị. BR-06, BR-08, tình huống "hai người cùng xác nhận suất cuối".</summary>
    public async Task<Guid> AcceptOfferAsync(Guid id, CancellationToken ct)
    {
        var sid = me.GetRequiredUserId();
        await ExpireOffersAsync(ct);
        await using var transaction = await db.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        var a = Guard.Found(await db.Applications.Include(x => x.JobPost).ThenInclude(p => p.Company).Include(x => x.JobPost).ThenInclude(p => p.Period)
            .FirstOrDefaultAsync(x => x.Id == id && x.StudentId == sid, ct), "Đơn ứng tuyển");
        if (a.Status != ApplicationStatus.Offered) throw new ConflictException("Đơn không có đề nghị nào đang chờ phản hồi (có thể đã hết hạn)");
        var post = a.JobPost;
        if (post.Company.VerifyStatus != CompanyVerifyStatus.Verified)
            throw new ConflictException("Doanh nghiệp đã bị khóa hoặc chưa được xác thực");
        if (post.AcceptedCount >= post.Quota) throw new ConflictException("Rất tiếc, tin đã hết chỗ");

        var period = post.Period;
        var existing = await db.Internships.FirstOrDefaultAsync(i => i.StudentId == sid && i.PeriodId == period.Id &&
            i.Status != InternshipStatus.Rejected && i.Status != InternshipStatus.Cancelled, ct);
        if (existing is { Status: not (InternshipStatus.Draft or InternshipStatus.NeedsRevision) })
            throw new ConflictException("Bạn đã có đăng ký thực tập hiệu lực trong đợt này (BR-01)");

        try
        {
            if (!await db.TryReserveJobPostQuotaAsync(post.Id, ct))
                throw new ConflictException("Rất tiếc, tin vừa hết chỗ");
            a.Status = ApplicationStatus.Accepted;
            a.RespondedAt = clock.GetUtcNow().UtcDateTime;

            var others = await db.Applications.Where(x => x.StudentId == sid && x.Id != id && Active.Contains(x.Status)).ToListAsync(ct);
            foreach (var o in others) { o.Status = ApplicationStatus.Withdrawn; o.RespondedAt = a.RespondedAt; }

            var c = post.Company;
            var i = existing ?? new InternshipEntity { PeriodId = period.Id, StudentId = sid };
            i.CompanyId = c.Id; i.ApplicationId = a.Id; i.Source = InternshipSource.SystemOffer;
            i.CompanyName = c.Name; i.CompanyTaxCode = c.TaxCode; i.WorkAddress = post.Location;
            i.PositionTitle = a.OfferPositionTitle ?? post.Title;
            i.MentorUserId = a.OfferMentorUserId;
            i.MentorName = a.OfferMentorName ?? c.RepresentativeName;
            i.StartDate = a.OfferStartDate ?? period.StartDate;
            i.EndDate = a.OfferEndDate ?? period.EndDate;
            if (a.OfferMentorUserId is { } mentorId)
            {
                var mentor = await db.CompanyMembers.Include(m => m.User).FirstOrDefaultAsync(m =>
                    m.UserId == mentorId && m.CompanyId == c.Id && m.MemberRole == CompanyMemberRole.Mentor, ct);
                if (mentor is null) throw new ConflictException("Mentor trong Offer không còn thuộc doanh nghiệp này");
                i.MentorEmail = mentor.User.Email;
                i.MentorPhone = mentor.User.Phone;
            }
            else
            {
                i.MentorEmail = c.ContactEmail;
                i.MentorPhone = c.ContactPhone;
            }
            i.Status = InternshipStatus.Pending;
            if (existing is null) db.Internships.Add(i);
            await notifier.NotifyCompanyAsync(c.Id, "Sinh viên xác nhận thực tập", $"{post.Title}", "OfferAccepted", a.Id.ToString(), ct);
            await notifier.NotifyRoleAsync(Role.Admin, "Đăng ký thực tập mới chờ duyệt", $"{c.Name} - {post.Title}", "InternshipPending", i.Id.ToString(), ct);
            await db.SaveChangesAsync(ct);
            if (transaction is not null) await transaction.CommitAsync(ct);
            return i.Id;
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Rất tiếc, tin vừa hết chỗ");
        }
    }

    public async Task DeclineOfferAsync(Guid id, CancellationToken ct)
    {
        var sid = me.GetRequiredUserId();
        var a = Guard.Found(await db.Applications.Include(x => x.JobPost).FirstOrDefaultAsync(x => x.Id == id && x.StudentId == sid, ct), "Đơn ứng tuyển");
        if (a.Status != ApplicationStatus.Offered) throw new ConflictException("Đơn không có đề nghị đang chờ");
        a.Status = ApplicationStatus.Withdrawn; a.RespondedAt = clock.GetUtcNow().UtcDateTime;
        await notifier.NotifyCompanyAsync(a.JobPost.CompanyId, "Sinh viên từ chối đề nghị", a.JobPost.Title, "OfferDeclined", a.Id.ToString(), ct);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>BR-07: đề nghị hết hạn sau N ngày nếu không phản hồi.</summary>
    public async Task ExpireOffersAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var offers = await db.Applications
            .Where(a => a.Status == ApplicationStatus.Offered && a.OfferExpiresAt <= now)
            .ToListAsync(ct);
        if (offers.Count == 0) return;

        foreach (var o in offers)
        {
            o.Status = ApplicationStatus.Expired;
            o.UpdatedAt = now;
            notifier.Notify(o.StudentId, "Đề nghị đã hết hạn", "Bạn không phản hồi kịp thời hạn.", "OfferExpired", o.Id.ToString());
        }
        await db.SaveChangesAsync(ct);
    }

    private async Task RequireVerifiedCompanyAsync(Guid companyId, CancellationToken ct)
    {
        if (!await db.Companies.AnyAsync(c => c.Id == companyId && c.VerifyStatus == CompanyVerifyStatus.Verified, ct))
            throw new ForbiddenException("Doanh nghiệp chưa được xác thực hoặc đã bị khóa");
    }
}
