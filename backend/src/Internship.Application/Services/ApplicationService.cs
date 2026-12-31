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
    DateTime? InterviewAt, string? InterviewLocation, string? InterviewNote, DateTime? OfferExpiresAt, string? RejectionReason, DateTime CreatedAt, DateTime? UpdatedAt = null,
    string? OfferPositionTitle = null, Guid? OfferMentorUserId = null, string? OfferMentorName = null, DateTime? OfferStartDate = null, DateTime? OfferEndDate = null);
public sealed record ApplicationHistoryItemDto(string Event, string? Reason, DateTime CreatedAt);
public sealed record ApplicationDecisionRequest(ApplicationStatus Status, DateTime? InterviewAt, string? InterviewLocation, string? InterviewNote, string? Reason,
    string? OfferPositionTitle = null, Guid? OfferMentorUserId = null, DateTime? OfferStartDate = null, DateTime? OfferEndDate = null);

public sealed class ApplicationService(IAppDbContext db, ICurrentUserService me, Notifier notifier, PeriodService periods,
    TimeProvider clock)
{
    private static readonly ApplicationStatus[] Active =
        [ApplicationStatus.Sent, ApplicationStatus.UnderReview, ApplicationStatus.Interview, ApplicationStatus.Offered];

    private static DateTime NormalizeUtc(DateTime value) =>
        value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc);

    /// <summary>Chiếu thẳng ra DTO trong SQL để danh sách không phải nạp cả entity + navigation.</summary>
    private static Expression<Func<JobApplication, ApplicationDto>> Projection(bool forCompany) => a => new ApplicationDto(
        a.Id, a.JobPostId, a.JobPost.Title, a.JobPost.Company.Name, a.StudentId, a.Student.User.FullName,
        a.Student.StudentCode, a.Student.Major, a.Student.Credits, a.Student.Skills, !forCompany || (a.Student.CvShareConsent && a.Status != ApplicationStatus.Withdrawn
            && a.Status != ApplicationStatus.Rejected && a.Status != ApplicationStatus.Expired) ? a.CvUrl : "", a.CoverLetter,
        a.Status, a.InterviewAt, a.InterviewLocation, a.InterviewNote, a.OfferExpiresAt, a.RejectionReason, a.CreatedAt, a.UpdatedAt,
        a.OfferPositionTitle, a.OfferMentorUserId, a.OfferMentorName, a.OfferStartDate, a.OfferEndDate);

    private static ApplicationDto ToDto(JobApplication a, bool showCv = true) => new(a.Id, a.JobPostId, a.JobPost.Title, a.JobPost.Company.Name,
        a.StudentId, a.Student.User.FullName, a.Student.StudentCode, a.Student.Major, a.Student.Credits, a.Student.Skills,
        showCv ? a.CvUrl : "", a.CoverLetter, a.Status, a.InterviewAt, a.InterviewLocation, a.InterviewNote, a.OfferExpiresAt,
        a.RejectionReason, a.CreatedAt, a.UpdatedAt,
        a.OfferPositionTitle, a.OfferMentorUserId, a.OfferMentorName, a.OfferStartDate, a.OfferEndDate);

    private IQueryable<JobApplication> Full() => db.Applications.Include(a => a.JobPost).ThenInclude(p => p.Company)
        .Include(a => a.JobPost).ThenInclude(p => p.Period)
        .Include(a => a.Student).ThenInclude(s => s.User);

    /// <summary>UC-SV-02.</summary>
    public async Task<ApplicationDto> ApplyAsync(ApplyRequest r, CancellationToken ct)
    {
        var sid = me.GetRequiredUserId();
        await ExpireOffersAsync(ct, sid);
        return await db.WithStudentLockAsync(sid, () => ApplyLockedAsync(sid, r, ct), ct);
    }

    private async Task<ApplicationDto> ApplyLockedAsync(Guid sid, ApplyRequest r, CancellationToken ct)
    {
        var student = Guard.Found(await db.Students.FirstOrDefaultAsync(s => s.UserId == sid, ct), "Hồ sơ sinh viên");
        await db.HoldJobPostForApplicationAsync(r.JobPostId, ct);
        var post = Guard.Found(await db.JobPosts.Include(p => p.Period).Include(p => p.Company).FirstOrDefaultAsync(p => p.Id == r.JobPostId, ct), "Tin tuyển dụng");
        var now = clock.GetUtcNow().UtcDateTime;

        if (post.Company.VerifyStatus != CompanyVerifyStatus.Verified) throw new ConflictException("Doanh nghiệp chưa được xác thực");
        if (post.Status != JobPostStatus.Open || post.Deadline < now) throw new ConflictException("Tin đã đóng hoặc hết hạn");
        if (post.AcceptedCount >= post.Quota) throw new ConflictException("Tin đã đủ chỉ tiêu");
        if (post.Period.Status != PeriodStatus.Open) throw new ConflictException("Đợt thực tập không còn mở");
        if (post.InternshipType != post.Period.Type) throw new ConflictException("Loại tin không khớp loại đợt thực tập");
        if (!student.CvShareConsent) throw new BadRequestException("Bạn cần đồng ý chia sẻ CV cho doanh nghiệp trước khi ứng tuyển");
        var cv = r.CvUrl ?? student.CvUrl;
        Guard.Require(!string.IsNullOrWhiteSpace(cv), "Hồ sơ chưa có CV");

        var file = await RecruitmentAccess.FileAsync(db, cv!, "cv", sid, ct);
        cv = $"/api/files/{file.Id}";

        var elig = await periods.CheckEligibilityAsync(sid, post.PeriodId, ct);
        var blocking = elig.Reasons.Where(x => !x.StartsWith("Đã có đăng ký")).ToList();
        if (blocking.Count > 0) throw new BadRequestException("Không đủ điều kiện: " + string.Join("; ", blocking));
        if (elig.Reasons.Any(x => x.StartsWith("Đã có đăng ký"))) throw new ConflictException("Bạn đã có đăng ký thực tập hiệu lực trong đợt này");

        var previous = await db.Applications.SingleOrDefaultAsync(a => a.JobPostId == post.Id && a.StudentId == sid, ct);
        if (previous != null && previous.Status != ApplicationStatus.Withdrawn)
            throw new ConflictException("Bạn đã ứng tuyển tin này");
        var max = post.Period.GetConfig().MaxApplicationsPerStudent;
        if (await db.Applications.CountAsync(a => a.StudentId == sid && Active.Contains(a.Status), ct) >= max)
            throw new ConflictException($"Bạn chỉ được có tối đa {max} đơn ứng tuyển đang xử lý (BR-05)");

        // Keep the unique (job, student) key. A resubmission starts with no prior decision.
        var app = previous ?? new JobApplication { JobPostId = post.Id, StudentId = sid };
        app.CvUrl = cv;
        app.CoverLetter = r.CoverLetter?.Trim();
        app.Status = ApplicationStatus.Sent;
        app.CreatedAt = now;
        app.InterviewAt = app.OfferedAt = app.OfferExpiresAt = app.RespondedAt = app.UpdatedAt = null;
        app.InterviewLocation = app.InterviewNote = app.RejectionReason = null;
        app.OfferPositionTitle = app.OfferMentorName = null;
        app.OfferMentorUserId = null;
        app.OfferStartDate = app.OfferEndDate = null;
        if (previous == null) db.Applications.Add(app);
        RecordHistory(app, previous == null ? "Submitted" : "Resubmitted");
        await notifier.NotifyCompanyAsync(post.CompanyId, "Có đơn ứng tuyển mới", $"{post.Title}", "ApplicationSubmitted", app.Id.ToString(), ct);
        await db.SaveChangesAsync(ct);
        return ToDto(await Full().FirstAsync(a => a.Id == app.Id, ct));
    }

    public async Task<IReadOnlyList<ApplicationDto>> ListMineAsync(CancellationToken ct)
    {
        var sid = me.GetRequiredUserId();
        await ExpireOffersAsync(ct, sid);
        return await db.Applications.AsNoTracking()
            .Where(a => a.StudentId == sid)
            .OrderByDescending(a => a.CreatedAt)
            .Select(Projection(forCompany: false))
            .ToListAsync(ct);
    }

    /// <summary>NTD-05: chỉ ứng viên của tin thuộc doanh nghiệp mình (US-NTD-01).</summary>
    public async Task<IReadOnlyList<ApplicationDto>> ListForCompanyAsync(Guid? jobPostId, ApplicationStatus? status, string? major, string? skill, CancellationToken ct)
    {
        var cid = await RecruitmentAccess.RecruiterAsync(db, me, ct);
        await ExpireOffersAsync(ct, companyId: cid);
        var q = db.Applications.AsNoTracking().Where(a => a.JobPost.CompanyId == cid);
        if (jobPostId.HasValue) q = q.Where(a => a.JobPostId == jobPostId);
        if (status.HasValue) q = q.Where(a => a.Status == status);
        if (!string.IsNullOrWhiteSpace(major)) q = q.Where(a => a.Student.Major.Contains(major));
        if (!string.IsNullOrWhiteSpace(skill)) q = q.Where(a => a.Student.Skills != null && a.Student.Skills.Contains(skill));
        return await q.OrderByDescending(a => a.CreatedAt).Select(Projection(forCompany: true)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ApplicationHistoryItemDto>> HistoryAsync(Guid id, CancellationToken ct)
    {
        var uid = me.GetRequiredUserId();
        var owned = db.Applications.Where(a => a.Id == id);
        if (me.Role == Role.Student)
            owned = owned.Where(a => a.StudentId == uid);
        else
        {
            var cid = await RecruitmentAccess.RecruiterAsync(db, me, ct);
            owned = owned.Where(a => a.JobPost.CompanyId == cid);
        }
        if (!await owned.AnyAsync(ct)) throw new NotFoundException("Không tìm thấy đơn ứng tuyển");
        var entityId = id.ToString();
        return await db.AuditLogs.AsNoTracking()
            .Where(l => l.EntityType == "ApplicationHistory" && l.EntityId == entityId)
            .OrderBy(l => l.CreatedAt).ThenBy(l => l.Id)
            .Select(l => new ApplicationHistoryItemDto(l.Action, l.Reason, l.CreatedAt))
            .ToListAsync(ct);
    }

    private void RecordHistory(JobApplication application, string action, string? reason = null) =>
        notifier.Audit(action, "ApplicationHistory", application.Id, reason: reason);

    public async Task<ApplicationDto> DecideAsync(Guid id, ApplicationDecisionRequest r, CancellationToken ct)
    {
        var cid = await RecruitmentAccess.RecruiterAsync(db, me, ct);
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

        var period = Guard.Found(await db.Periods.FindAsync([a.JobPost.PeriodId], ct), "Đợt thực tập");
        if (r.Status != ApplicationStatus.Rejected && (period.Status != PeriodStatus.Open ||
            a.JobPost.Status is not (JobPostStatus.Open or JobPostStatus.Expired)))
            throw new ConflictException("Tin không còn nhận ứng viên hoặc đợt đã đóng");

        switch (r.Status)
        {
            case ApplicationStatus.Interview:
                Guard.Require(r.InterviewAt?.ToUniversalTime() > now && !string.IsNullOrWhiteSpace(r.InterviewLocation),
                    "Cần nhập thời gian phỏng vấn trong tương lai và địa điểm");
                a.InterviewAt = r.InterviewAt!.Value.ToUniversalTime(); a.InterviewLocation = r.InterviewLocation; a.InterviewNote = r.InterviewNote;
                break;
            case ApplicationStatus.Offered:
                if (a.JobPost.AcceptedCount >= a.JobPost.Quota) throw new ConflictException("Tin đã đủ chỉ tiêu");
                if (r.OfferPositionTitle is not null)
                {
                    var positionTitle = r.OfferPositionTitle.Trim();
                    Guard.Require(positionTitle.Length > 0, "Cần nhập vị trí trong Offer");
                    Guard.Require(positionTitle.Length <= 200, "Vị trí trong Offer không được vượt quá 200 ký tự");
                    a.OfferPositionTitle = positionTitle;
                }
                else
                {
                    a.OfferPositionTitle = a.JobPost.Title;
                }
                if (r.OfferMentorUserId is { } mentorId)
                {
                    var mentor = await db.CompanyMembers.Include(m => m.User).FirstOrDefaultAsync(m =>
                        m.UserId == mentorId && m.CompanyId == a.JobPost.CompanyId &&
                        m.MemberRole == CompanyMemberRole.Mentor && m.User.Status == UserStatus.Active, ct);
                    if (mentor is null) throw new BadRequestException("Mentor phải thuộc doanh nghiệp này và đang hoạt động");
                    a.OfferMentorUserId = mentor.UserId;
                    a.OfferMentorName = mentor.User.FullName;
                }
                else
                {
                    a.OfferMentorUserId = null;
                    a.OfferMentorName = a.JobPost.Company.RepresentativeName;
                }
                if (r.OfferStartDate.HasValue || r.OfferEndDate.HasValue)
                {
                    if (r.OfferStartDate is not { } offerStart || r.OfferEndDate is not { } offerEnd)
                        throw new BadRequestException("Cần nhập đủ ngày bắt đầu và kết thúc trong Offer");
                    var offerStartUtc = NormalizeUtc(offerStart);
                    var offerEndUtc = NormalizeUtc(offerEnd);
                    var periodStartUtc = NormalizeUtc(period.StartDate);
                    var periodEndUtc = NormalizeUtc(period.EndDate);
                    Guard.Require(offerStartUtc <= offerEndUtc, "Ngày kết thúc phải từ ngày bắt đầu trở đi");
                    Guard.Require(offerStartUtc.Date >= periodStartUtc.Date &&
                        offerEndUtc.Date <= periodEndUtc.Date,
                        "Thời gian Offer phải nằm trong thời gian của đợt thực tập");
                    a.OfferStartDate = offerStartUtc;
                    a.OfferEndDate = offerEndUtc;
                }
                else
                {
                    a.OfferStartDate = period.StartDate;
                    a.OfferEndDate = period.EndDate;
                }
                var days = period.GetConfig().OfferExpiryDays;
                a.OfferedAt = now; a.OfferExpiresAt = now.AddDays(days);
                break;
            case ApplicationStatus.Rejected:
                Guard.Require(!string.IsNullOrWhiteSpace(r.Reason), "Phải nhập lý do từ chối");
                a.RejectionReason = r.Reason;
                break;
        }
        a.Status = r.Status;
        a.UpdatedAt = now;
        RecordHistory(a, r.Status.ToString(), r.Status == ApplicationStatus.Rejected ? a.RejectionReason : null);
        var msg = r.Status switch
        {
            ApplicationStatus.Offered => $"{a.JobPost.Company.Name} gửi đề nghị nhận thực tập vị trí {a.OfferPositionTitle ?? a.JobPost.Title}. Vui lòng phản hồi trước {a.OfferExpiresAt:dd/MM/yyyy HH:mm} UTC.",
            ApplicationStatus.Interview => $"Lịch phỏng vấn: {a.InterviewAt:dd/MM/yyyy HH:mm} UTC tại {a.InterviewLocation}",
            ApplicationStatus.Rejected => $"Đơn bị từ chối: {r.Reason}",
            _ => "Đơn của bạn đang được xem xét"
        };
        var eventName = r.Status switch
        {
            ApplicationStatus.Interview => "InterviewScheduled",
            ApplicationStatus.Offered => "OfferSent",
            _ => "ApplicationStatus"
        };
        notifier.Notify(a.StudentId, "Cập nhật đơn ứng tuyển", msg, eventName, a.Id.ToString());
        await db.SaveChangesAsync(ct);
        return ToDto(a, a.Student.CvShareConsent && a.Status != ApplicationStatus.Rejected);
    }

    public async Task WithdrawAsync(Guid id, CancellationToken ct)
    {
        var sid = me.GetRequiredUserId();
        var a = Guard.Found(await db.Applications.FirstOrDefaultAsync(x => x.Id == id && x.StudentId == sid, ct), "Đơn ứng tuyển");
        if (a.Status == ApplicationStatus.Offered)
        {
            await DeclineOfferAsync(id, ct, "Sinh viên rút đơn");
            return;
        }
        if (!Active.Contains(a.Status)) throw new ConflictException("Đơn không còn ở trạng thái có thể rút");
        a.Status = ApplicationStatus.Withdrawn;
        a.UpdatedAt = a.RespondedAt = clock.GetUtcNow().UtcDateTime;
        RecordHistory(a, "Withdrawn");
        await db.SaveChangesAsync(ct);
    }

    /// <summary>UC-SV: xác nhận đề nghị. BR-06, BR-08, tình huống "hai người cùng xác nhận suất cuối".</summary>
    public async Task<Guid> AcceptOfferAsync(Guid id, CancellationToken ct)
    {
        var sid = me.GetRequiredUserId();
        await ExpireOffersAsync(ct, sid);
        return await db.WithStudentLockAsync(sid, () => AcceptLockedAsync(sid, id, ct), ct);
    }

    private async Task<Guid> AcceptLockedAsync(Guid sid, Guid id, CancellationToken ct)
    {
        var a = Guard.Found(await db.Applications.Include(x => x.JobPost).ThenInclude(p => p.Company).Include(x => x.JobPost).ThenInclude(p => p.Period)
            .FirstOrDefaultAsync(x => x.Id == id && x.StudentId == sid, ct), "Đơn ứng tuyển");
        if (a.Status != ApplicationStatus.Offered) throw new ConflictException("Đơn không có đề nghị nào đang chờ phản hồi (có thể đã hết hạn)");
        var now = clock.GetUtcNow().UtcDateTime;
        if (a.OfferExpiresAt is null || a.OfferExpiresAt < now) throw new ConflictException("Đề nghị đã hết hạn");
        var post = a.JobPost;
        if (post.Company.VerifyStatus != CompanyVerifyStatus.Verified || post.Period.Status != PeriodStatus.Open
            || post.Status is not (JobPostStatus.Open or JobPostStatus.Expired or JobPostStatus.QuotaReached))
            throw new ConflictException("Doanh nghiệp, tin tuyển dụng hoặc đợt thực tập không còn hợp lệ");
        if (post.AcceptedCount >= post.Quota) throw new ConflictException("Rất tiếc, tin đã hết chỗ");

        var period = post.Period;
        var existing = await db.Internships.FirstOrDefaultAsync(i => i.StudentId == sid && i.PeriodId == period.Id &&
            i.Status != InternshipStatus.Rejected && i.Status != InternshipStatus.Cancelled, ct);
        if (existing is not null && (existing.Source == InternshipSource.SystemOffer || existing.Status is not (InternshipStatus.Draft or InternshipStatus.NeedsRevision)))
            throw new ConflictException("Bạn đã có đăng ký thực tập hiệu lực trong đợt này (BR-01)");

        var c = post.Company;
        User? activeMentor = null;
        if (a.OfferMentorUserId is { } mentorId)
        {
            activeMentor = (await db.CompanyMembers.Include(m => m.User).FirstOrDefaultAsync(m =>
                m.UserId == mentorId && m.CompanyId == c.Id &&
                m.MemberRole == CompanyMemberRole.Mentor && m.User.Status == UserStatus.Active, ct))?.User
                ?? throw new ConflictException("Mentor trong Offer không còn hoạt động hoặc không còn thuộc doanh nghiệp này");
        }

        try
        {
            post.AcceptedCount++;
            if (post.AcceptedCount >= post.Quota) post.Status = JobPostStatus.QuotaReached;
            a.Status = ApplicationStatus.Accepted;
            a.UpdatedAt = a.RespondedAt = now;
            RecordHistory(a, "Accepted");

            var others = await db.Applications.Where(x => x.StudentId == sid && x.Id != id && Active.Contains(x.Status)).ToListAsync(ct);
            foreach (var other in others)
            {
                other.Status = ApplicationStatus.Withdrawn;
                other.UpdatedAt = other.RespondedAt = now;
                RecordHistory(other, "AutoWithdrawn", "Sinh viên đã nhận đề nghị thực tập khác");
            }

            var i = existing ?? new InternshipEntity { PeriodId = period.Id, StudentId = sid };
            i.CompanyId = c.Id; i.ApplicationId = a.Id; i.Source = InternshipSource.SystemOffer;
            i.CompanyName = c.Name; i.CompanyTaxCode = c.TaxCode; i.WorkAddress = post.Location;
            i.PositionTitle = a.OfferPositionTitle ?? post.Title;
            i.MentorUserId = a.OfferMentorUserId;
            i.MentorName = a.OfferMentorName ?? c.RepresentativeName;
            i.StartDate = a.OfferStartDate ?? period.StartDate;
            i.EndDate = a.OfferEndDate ?? period.EndDate;
            if (activeMentor is not null)
            {
                i.MentorEmail = activeMentor.Email;
                i.MentorPhone = activeMentor.Phone;
            }
            else
            {
                i.MentorEmail = c.ContactEmail;
                i.MentorPhone = c.ContactPhone;
            }
            i.AcceptanceLetterUrl = null;
            i.ReviewNote = null;
            i.EligibilityExceptionReason = null;
            i.UpdatedAt = now;
            i.Status = InternshipStatus.Pending;
            if (existing is null) db.Internships.Add(i);
            await notifier.NotifyCompanyAsync(c.Id, "Sinh viên xác nhận thực tập", $"{post.Title}", "OfferAccepted", a.Id.ToString(), ct);
            await notifier.NotifyRoleAsync(Role.Admin, "Đăng ký thực tập mới chờ duyệt", $"{c.Name} - {post.Title}", "InternshipPending", i.Id.ToString(), ct);
            await db.SaveChangesAsync(ct);
            return i.Id;
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Rất tiếc, tin vừa hết chỗ");
        }
    }

    public async Task DeclineOfferAsync(Guid id, CancellationToken ct, string? reason = null)
    {
        var sid = me.GetRequiredUserId();
        var a = Guard.Found(await db.Applications.Include(x => x.JobPost).FirstOrDefaultAsync(x => x.Id == id && x.StudentId == sid, ct), "Đơn ứng tuyển");
        if (a.Status != ApplicationStatus.Offered || a.OfferExpiresAt is null || a.OfferExpiresAt < clock.GetUtcNow().UtcDateTime)
            throw new ConflictException("Đơn không có đề nghị đang chờ hoặc đã hết hạn");
        a.RejectionReason = string.IsNullOrWhiteSpace(reason) ? "Sinh viên từ chối đề nghị" : reason.Trim();
        a.Status = ApplicationStatus.Withdrawn; a.UpdatedAt = a.RespondedAt = clock.GetUtcNow().UtcDateTime;
        RecordHistory(a, "Declined", a.RejectionReason);
        await notifier.NotifyCompanyAsync(a.JobPost.CompanyId, "Sinh viên từ chối đề nghị", $"{a.JobPost.Title} — {a.RejectionReason}", "OfferDeclined", a.Id.ToString(), ct);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>BR-07: đề nghị hết hạn sau N ngày nếu không phản hồi.</summary>
    public async Task ExpireOffersAsync(CancellationToken ct, Guid? studentId = null, Guid? companyId = null)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var query = db.Applications.Where(a => a.Status == ApplicationStatus.Offered && a.OfferExpiresAt < now);
        if (studentId.HasValue) query = query.Where(a => a.StudentId == studentId);
        if (companyId.HasValue) query = query.Where(a => a.JobPost.CompanyId == companyId);

        // Status is a concurrency token. Persist expiry and its notification in the same transaction.
        var offers = await query.ToListAsync(ct);
        if (offers.Count == 0) return;
        foreach (var offer in offers)
        {
            offer.Status = ApplicationStatus.Expired;
            offer.UpdatedAt = now;
            RecordHistory(offer, "Expired");
            notifier.Notify(offer.StudentId, "Đề nghị đã hết hạn", "Bạn không phản hồi kịp thời hạn.", "OfferExpired", offer.Id.ToString());
        }
        await db.SaveChangesAsync(ct);
    }
}
