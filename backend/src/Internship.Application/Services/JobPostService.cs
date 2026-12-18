using System.Linq.Expressions;
using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.Services;

public sealed record JobPostRequest(Guid PeriodId, string Title, InternshipType InternshipType, string Major,
    string Description, string Requirements, string Location, WorkMode WorkMode, string? Allowance, int Quota, DateTime Deadline);
public sealed record JobPostDto(Guid Id, Guid CompanyId, string CompanyName, string? CompanyLogo, Guid PeriodId, string Title,
    InternshipType InternshipType, string Major, string Description, string Requirements, string Location, WorkMode WorkMode,
    string? Allowance, int Quota, int AcceptedCount, DateTime Deadline, JobPostStatus Status, string? RejectionReason, DateTime CreatedAt);
public sealed record JobPostFilter(string? Q, string? Major, string? Location, WorkMode? WorkMode, InternshipType? Type, Guid? PeriodId);
public sealed record RejectRequest(string Reason);

public sealed class JobPostService(IAppDbContext db, ICurrentUserService me, Notifier notifier, TimeProvider clock)
{
    private static JobPostDto ToDto(JobPost p) => new(p.Id, p.CompanyId, p.Company.Name, p.Company.LogoUrl, p.PeriodId, p.Title,
        p.InternshipType, p.Major, p.Description, p.Requirements, p.Location, p.WorkMode, p.Allowance, p.Quota, p.AcceptedCount,
        p.Deadline, p.Status, p.RejectionReason, p.CreatedAt);

    /// <summary>Chiếu thẳng ra DTO trong SQL cho các danh sách (không nạp entity + navigation).</summary>
    private static readonly Expression<Func<JobPost, JobPostDto>> Projection = p => new JobPostDto(
        p.Id, p.CompanyId, p.Company.Name, p.Company.LogoUrl, p.PeriodId, p.Title, p.InternshipType, p.Major,
        p.Description, p.Requirements, p.Location, p.WorkMode, p.Allowance, p.Quota, p.AcceptedCount, p.Deadline,
        p.Status, p.RejectionReason, p.CreatedAt);

    private async Task<Guid> MyCompanyAsync(CancellationToken ct)
    {
        var m = await db.CompanyMembers.Include(x => x.Company).FirstOrDefaultAsync(x => x.UserId == me.GetRequiredUserId(), ct)
            ?? throw new ForbiddenException("Bạn không thuộc doanh nghiệp nào");
        if (m.Company.VerifyStatus != CompanyVerifyStatus.Verified)
            throw new ForbiddenException("Doanh nghiệp chưa được xác thực (BR-04)");
        if (m.MemberRole == CompanyMemberRole.Mentor) throw new ForbiddenException("Mentor không có quyền quản lý tin tuyển dụng");
        return m.CompanyId;
    }

    /// <summary>SV-04: danh sách tin công khai (đã duyệt, còn hạn).</summary>
    public async Task<PagedResult<JobPostDto>> SearchPublicAsync(JobPostFilter f, int page, int pageSize, CancellationToken ct)
    {
        await ExpireAsync(ct);
        var q = db.JobPosts.AsNoTracking()
            .Where(p => p.Status == JobPostStatus.Open);
        if (!string.IsNullOrWhiteSpace(f.Q)) q = q.Where(p => p.Title.Contains(f.Q) || p.Company.Name.Contains(f.Q) || p.Description.Contains(f.Q));
        if (!string.IsNullOrWhiteSpace(f.Major)) q = q.Where(p => p.Major.Contains(f.Major));
        if (!string.IsNullOrWhiteSpace(f.Location)) q = q.Where(p => p.Location.Contains(f.Location));
        if (f.WorkMode.HasValue) q = q.Where(p => p.WorkMode == f.WorkMode);
        if (f.Type.HasValue) q = q.Where(p => p.InternshipType == f.Type);
        if (f.PeriodId.HasValue) q = q.Where(p => p.PeriodId == f.PeriodId);
        return await q.OrderByDescending(p => p.CreatedAt).Select(Projection).ToPagedAsync(page, pageSize, ct);
    }

    public async Task<JobPostDto> GetAsync(Guid id, CancellationToken ct)
    {
        var p = Guard.Found(await db.JobPosts.AsNoTracking().Include(x => x.Company).FirstOrDefaultAsync(x => x.Id == id, ct), "Tin tuyển dụng");
        var visible = p.Status is JobPostStatus.Open or JobPostStatus.QuotaReached or JobPostStatus.Expired or JobPostStatus.Closed;
        if (!visible)
        {
            var cid = me.UserId is { } uid ? await notifier.CompanyIdOfAsync(uid, ct) : null;
            if (me.Role != Role.Admin && cid != p.CompanyId) throw new NotFoundException("Tin tuyển dụng không tồn tại");
        }
        return ToDto(p);
    }

    public async Task<IReadOnlyList<JobPostDto>> ListMineAsync(JobPostStatus? status, CancellationToken ct)
    {
        var cid = await notifier.CompanyIdOfAsync(me.GetRequiredUserId(), ct) ?? throw new ForbiddenException("Bạn không thuộc doanh nghiệp nào");
        var q = db.JobPosts.AsNoTracking().Where(p => p.CompanyId == cid);
        if (status.HasValue) q = q.Where(p => p.Status == status);
        return await q.OrderByDescending(p => p.CreatedAt).Select(Projection).ToListAsync(ct);
    }

    /// <summary>AD-03: hàng chờ duyệt tin của Giáo vụ.</summary>
    public async Task<IReadOnlyList<JobPostDto>> ListPendingAsync(CancellationToken ct) =>
        await db.JobPosts.AsNoTracking().Where(p => p.Status == JobPostStatus.PendingApproval)
            .OrderBy(p => p.CreatedAt).Select(Projection).ToListAsync(ct);

    public async Task<JobPostDto> CreateAsync(JobPostRequest r, CancellationToken ct)
    {
        var cid = await MyCompanyAsync(ct);
        var post = new JobPost { CompanyId = cid };
        await ApplyAsync(post, r, ct);
        db.JobPosts.Add(post);
        await db.SaveChangesAsync(ct);
        return await GetAsync(post.Id, ct);
    }

    public async Task<JobPostDto> UpdateAsync(Guid id, JobPostRequest r, CancellationToken ct)
    {
        var cid = await MyCompanyAsync(ct);
        var post = Guard.Found(await db.JobPosts.FirstOrDefaultAsync(p => p.Id == id && p.CompanyId == cid, ct), "Tin tuyển dụng");
        if (post.Status is JobPostStatus.Closed or JobPostStatus.Expired) throw new ConflictException("Tin đã đóng, hãy nhân bản để đăng lại");
        var needsReapproval = post.Status == JobPostStatus.Open &&
            (post.Title != r.Title || post.Description != r.Description || post.Requirements != r.Requirements || post.Quota != r.Quota);
        await ApplyAsync(post, r, ct);
        if (needsReapproval) post.Status = JobPostStatus.PendingApproval; // UC-NTD-02: sửa nội dung chính phải duyệt lại
        post.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
        return await GetAsync(post.Id, ct);
    }

    public async Task<JobPostDto> CloneAsync(Guid id, CancellationToken ct)
    {
        var cid = await MyCompanyAsync(ct);
        var o = Guard.Found(await db.JobPosts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id && p.CompanyId == cid, ct), "Tin tuyển dụng");
        var copy = new JobPost
        {
            CompanyId = cid, PeriodId = o.PeriodId, Title = o.Title + " (bản sao)", InternshipType = o.InternshipType,
            Major = o.Major, Description = o.Description, Requirements = o.Requirements, Location = o.Location,
            WorkMode = o.WorkMode, Allowance = o.Allowance, Quota = o.Quota, Deadline = o.Deadline
        };
        db.JobPosts.Add(copy);
        await db.SaveChangesAsync(ct);
        return await GetAsync(copy.Id, ct);
    }

    public async Task SubmitAsync(Guid id, CancellationToken ct)
    {
        var cid = await MyCompanyAsync(ct);
        var post = Guard.Found(await db.JobPosts.Include(p => p.Company).FirstOrDefaultAsync(p => p.Id == id && p.CompanyId == cid, ct), "Tin tuyển dụng");
        if (post.Status is not (JobPostStatus.Draft or JobPostStatus.Rejected)) throw new ConflictException("Chỉ tin nháp hoặc bị từ chối mới gửi duyệt được");
        post.Status = JobPostStatus.PendingApproval;
        post.RejectionReason = null;
        await notifier.NotifyRoleAsync(Role.Admin, "Tin tuyển dụng chờ duyệt", $"{post.Company.Name}: {post.Title}", "JobPostPending", post.Id.ToString(), ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task CloseAsync(Guid id, CancellationToken ct)
    {
        var cid = await MyCompanyAsync(ct);
        var post = Guard.Found(await db.JobPosts.FirstOrDefaultAsync(p => p.Id == id && p.CompanyId == cid, ct), "Tin tuyển dụng");
        post.Status = JobPostStatus.Closed;
        await db.SaveChangesAsync(ct);
    }

    public async Task ApproveAsync(Guid id, CancellationToken ct)
    {
        var post = Guard.Found(await db.JobPosts.Include(p => p.Company).Include(p => p.Period)
            .FirstOrDefaultAsync(p => p.Id == id, ct), "Tin tuyển dụng");
        if (post.Status != JobPostStatus.PendingApproval) throw new ConflictException("Tin không ở trạng thái chờ duyệt");
        if (post.Company.VerifyStatus != CompanyVerifyStatus.Verified)
            throw new ConflictException("Không thể duyệt tin của doanh nghiệp chưa xác thực hoặc đã bị khóa");
        if (post.Period.Status != PeriodStatus.Open || post.Period.Type != post.InternshipType)
            throw new ConflictException("Đợt thực tập không còn mở hoặc loại tin không khớp");
        post.Status = JobPostStatus.Open;
        post.ApprovedByUserId = me.UserId; post.ApprovedAt = clock.GetUtcNow().UtcDateTime;
        await notifier.NotifyCompanyAsync(post.CompanyId, "Tin đã được duyệt", post.Title, "JobPostDecision", post.Id.ToString(), ct);
        notifier.Audit("ApproveJobPost", "JobPost", post.Id);
        await db.SaveChangesAsync(ct);
    }

    public async Task RejectAsync(Guid id, RejectRequest r, CancellationToken ct)
    {
        Guard.Require(!string.IsNullOrWhiteSpace(r.Reason), "Phải nhập lý do từ chối");
        var post = Guard.Found(await db.JobPosts.FirstOrDefaultAsync(p => p.Id == id, ct), "Tin tuyển dụng");
        if (post.Status != JobPostStatus.PendingApproval) throw new ConflictException("Tin không ở trạng thái chờ duyệt");
        post.Status = JobPostStatus.Rejected; post.RejectionReason = r.Reason;
        await notifier.NotifyCompanyAsync(post.CompanyId, "Tin bị từ chối", r.Reason, "JobPostDecision", post.Id.ToString(), ct);
        notifier.Audit("RejectJobPost", "JobPost", post.Id, reason: r.Reason);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Tin quá hạn chuyển "Hết hạn".</summary>
    public async Task ExpireAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        await db.JobPosts
            .Where(p => p.Status == JobPostStatus.Open && p.Deadline < now)
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.Status, JobPostStatus.Expired)
                .SetProperty(p => p.UpdatedAt, now), ct);
    }

    private async Task ApplyAsync(JobPost p, JobPostRequest r, CancellationToken ct)
    {
        Guard.Require(!string.IsNullOrWhiteSpace(r.Title), "Tiêu đề không được trống");
        Guard.Require(r.Quota > 0, "Chỉ tiêu phải lớn hơn 0");
        Guard.Require(r.Deadline > clock.GetUtcNow().UtcDateTime, "Hạn nộp phải ở tương lai");
        var period = Guard.Found(await db.Periods.FindAsync([r.PeriodId], ct), "Đợt thực tập");
        if (period.Status != PeriodStatus.Open) throw new ConflictException("Chỉ được đăng tin cho đợt đang mở");
        if (period.Type != r.InternshipType) throw new BadRequestException("Loại tin tuyển dụng phải khớp với loại đợt thực tập");
        p.PeriodId = r.PeriodId; p.Title = r.Title.Trim(); p.InternshipType = r.InternshipType; p.Major = r.Major;
        p.Description = r.Description; p.Requirements = r.Requirements; p.Location = r.Location; p.WorkMode = r.WorkMode;
        p.Allowance = r.Allowance; p.Quota = r.Quota; p.Deadline = r.Deadline.ToUniversalTime();
        if (p.AcceptedCount > p.Quota) throw new BadRequestException("Chỉ tiêu không được nhỏ hơn số SV đã xác nhận");
    }
}
