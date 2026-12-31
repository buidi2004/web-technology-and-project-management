using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.Services;

public sealed record CompanyDto(Guid Id, string TaxCode, string Name, string Address, string? Industry, string? Website,
    string? Description, string? LogoUrl, string RepresentativeName, string ContactEmail, string? ContactPhone,
    string? ProofDocumentUrl, CompanyVerifyStatus VerifyStatus, string? VerifyNote, DateTime CreatedAt);
public sealed record UpdateCompanyRequest(string? Address, string? Industry, string? Website, string? Description,
    string? LogoUrl, string? ContactPhone, string? ProofDocumentUrl = null);
public sealed record VerifyDecisionRequest(bool Approve, string? Note);
public sealed record InviteMemberRequest(string FullName, string Email, string Password, CompanyMemberRole MemberRole, string? Position);
public sealed record CompanyMemberDto(Guid UserId, string FullName, string Email, CompanyMemberRole MemberRole, string Position);

public sealed class CompanyService(IAppDbContext db, ICurrentUserService me, Notifier notifier, IPasswordHasher hasher, TimeProvider clock)
{
    private static CompanyDto ToDto(Company c) => new(c.Id, c.TaxCode, c.Name, c.Address, c.Industry, c.Website, c.Description,
        c.LogoUrl, c.RepresentativeName, c.ContactEmail, c.ContactPhone, c.ProofDocumentUrl, c.VerifyStatus, c.VerifyNote, c.CreatedAt);

    public Task<PagedResult<CompanyDto>> ListAsync(CompanyVerifyStatus? status, string? q, int page, int pageSize, CancellationToken ct)
    {
        var query = db.Companies.AsNoTracking().AsQueryable();
        RecruitmentAccess.RequireAdmin(me);
        if (status.HasValue) query = query.Where(c => c.VerifyStatus == status);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(c => c.Name.Contains(q) || c.TaxCode.Contains(q));
        return query.OrderByDescending(c => c.CreatedAt).Select(c => ToDto(c)).ToPagedAsync(page, pageSize, ct);
    }

    public async Task<CompanyDto> GetAsync(Guid id, CancellationToken ct)
    {
        var uid = me.GetRequiredUserId();
        var dto = ToDto(Guard.Found(await db.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct), "Doanh nghiệp"));
        if (me.Role == Role.Admin || await notifier.CompanyIdOfAsync(uid, ct) == id) return dto;
        if (dto.VerifyStatus != CompanyVerifyStatus.Verified) throw new NotFoundException("Doanh nghiệp không tồn tại");
        return dto with { ProofDocumentUrl = null, VerifyNote = null };
    }

    public async Task<CompanyDto> GetMineAsync(CancellationToken ct)
    {
        var cid = await notifier.CompanyIdOfAsync(me.GetRequiredUserId(), ct) ?? throw new ForbiddenException("Bạn không thuộc doanh nghiệp nào");
        return await GetAsync(cid, ct);
    }

    public async Task<CompanyDto> UpdateMineAsync(UpdateCompanyRequest r, CancellationToken ct)
    {
        var cid = await notifier.CompanyIdOfAsync(me.GetRequiredUserId(), ct) ?? throw new ForbiddenException("Bạn không thuộc doanh nghiệp nào");
        var c = await db.Companies.FirstAsync(x => x.Id == cid, ct);
        if (c.VerifyStatus == CompanyVerifyStatus.Locked) throw new ForbiddenException("Doanh nghiệp đã bị khóa");
        RecruitmentAccess.CheckWebUrl(r.Website);
        RecruitmentAccess.CheckWebUrl(r.LogoUrl);
        if (r.Address is not null)
        {
            Guard.Require(!string.IsNullOrWhiteSpace(r.Address), "Địa chỉ không được trống");
            c.Address = r.Address.Trim();
        }
        if (r.ProofDocumentUrl is not null && r.ProofDocumentUrl != c.ProofDocumentUrl)
        {
            var proof = await RecruitmentAccess.FileAsync(db, r.ProofDocumentUrl, "company", me.GetRequiredUserId(), ct);
            c.ProofDocumentUrl = $"/api/files/{proof.Id}";
            notifier.Audit("UpdateCompanyProof", "Company", cid);
        }
        if (r.Industry is not null) c.Industry = r.Industry;
        if (r.Website is not null) c.Website = r.Website;
        if (r.Description is not null) c.Description = r.Description;
        if (r.LogoUrl is not null) c.LogoUrl = r.LogoUrl;
        if (r.ContactPhone is not null) c.ContactPhone = r.ContactPhone;
        c.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
        return ToDto(c);
    }

    /// <summary>AD-03: duyệt, từ chối doanh nghiệp.</summary>
    public async Task<CompanyDto> VerifyAsync(Guid id, VerifyDecisionRequest r, CancellationToken ct)
    {
        var c = Guard.Found(await db.Companies.FirstOrDefaultAsync(x => x.Id == id, ct), "Doanh nghiệp");
        RecruitmentAccess.RequireAdmin(me);
        if (c.VerifyStatus is CompanyVerifyStatus.Verified or CompanyVerifyStatus.Locked)
            throw new ConflictException("Hồ sơ này đã được duyệt hoặc bị khóa");
        if (!r.Approve && string.IsNullOrWhiteSpace(r.Note)) throw new BadRequestException("Phải nhập lý do từ chối");
        var old = c.VerifyStatus;
        c.VerifyStatus = r.Approve ? CompanyVerifyStatus.Verified : CompanyVerifyStatus.Rejected;
        c.VerifyNote = r.Note;
        c.VerifiedByUserId = me.UserId;
        c.VerifiedAt = clock.GetUtcNow().UtcDateTime;
        var users = await db.Users
            .Where(u => db.CompanyMembers.Any(m => m.CompanyId == id && m.UserId == u.Id))
            .ToListAsync(ct);
        foreach (var u in users)
        {
            if (r.Approve && u.Status == UserStatus.PendingVerification) u.Status = UserStatus.Active;
            notifier.Notify(u.Id, r.Approve ? "Doanh nghiệp đã được xác thực" : "Doanh nghiệp bị từ chối",
                r.Approve ? "Tài khoản của bạn đã được kích hoạt." : $"Lý do: {r.Note}", "CompanyVerified", c.Id.ToString());
        }
        notifier.Audit("VerifyCompany", "Company", c.Id, new { old }, new { c.VerifyStatus }, r.Note);
        await db.SaveChangesAsync(ct);
        return ToDto(c);
    }

    public async Task LockAsync(Guid id, string reason, CancellationToken ct)
    {
        var c = Guard.Found(await db.Companies.FirstOrDefaultAsync(x => x.Id == id, ct), "Doanh nghiệp");
        RecruitmentAccess.RequireAdmin(me);
        Guard.Require(!string.IsNullOrWhiteSpace(reason), "Phải nhập lý do khóa");
        if (c.VerifyStatus == CompanyVerifyStatus.Locked) throw new ConflictException("Doanh nghiệp đã bị khóa");
        c.VerifyStatus = CompanyVerifyStatus.Locked;
        c.VerifyNote = reason;
        // khóa luôn các tin chưa kết thúc
        var posts = await db.JobPosts.Where(p => p.CompanyId == id && (p.Status == JobPostStatus.Draft ||
            p.Status == JobPostStatus.Open || p.Status == JobPostStatus.PendingApproval ||
            p.Status == JobPostStatus.QuotaReached)).ToListAsync(ct);
        foreach (var p in posts) p.Status = JobPostStatus.Closed;
        await notifier.NotifyCompanyAsync(id, "Doanh nghiệp đã bị khóa", reason, "CompanyLocked", id.ToString(), ct);
        notifier.Audit("LockCompany", "Company", c.Id, reason: reason);
        await db.SaveChangesAsync(ct);
    }

    // NTD-03: HR / Mentor
    public async Task<IReadOnlyList<CompanyMemberDto>> MembersAsync(CancellationToken ct)
    {
        var cid = await notifier.CompanyIdOfAsync(me.GetRequiredUserId(), ct) ?? throw new ForbiddenException("Bạn không thuộc doanh nghiệp nào");
        return await db.CompanyMembers.AsNoTracking().Where(m => m.CompanyId == cid)
            .Select(m => new CompanyMemberDto(m.UserId, m.User.FullName, m.User.Email, m.MemberRole, m.Position)).ToListAsync(ct);
    }

    public async Task<CompanyMemberDto> InviteMemberAsync(InviteMemberRequest r, CancellationToken ct)
    {
        var member = await db.CompanyMembers.Include(m => m.Company).FirstOrDefaultAsync(m => m.UserId == me.GetRequiredUserId(), ct)
            ?? throw new ForbiddenException("Bạn không thuộc doanh nghiệp nào");
        if (member.MemberRole != CompanyMemberRole.Admin) throw new ForbiddenException("Chỉ quản trị doanh nghiệp mới thêm được thành viên");
        if (member.Company.VerifyStatus != CompanyVerifyStatus.Verified) throw new ForbiddenException("Doanh nghiệp chưa được xác thực");
        var email = (r.Email ?? "").Trim().ToLowerInvariant();
        Guard.Require(email.Length <= 100 && System.Net.Mail.MailAddress.TryCreate(email, out var parsed)
            && parsed.Address == email && email.Contains('.'), "Email không hợp lệ");
        Guard.Require(Enum.IsDefined(r.MemberRole) && !string.IsNullOrWhiteSpace(r.FullName)
            && r.FullName.Length <= 200, "Thông tin thành viên không hợp lệ");
        if (await db.Users.AnyAsync(u => u.Email == email || u.Username == email, ct)) throw new ConflictException("Email đã được sử dụng");
        Guard.Require(r.Password is { Length: >= 8 }, "Mật khẩu tối thiểu 8 ký tự");
        var user = new User { Email = email, Username = email, FullName = r.FullName, Role = Role.CompanyMember, PasswordHash = hasher.Hash(r.Password) };
        db.Users.Add(user);
        db.CompanyMembers.Add(new CompanyMember { User = user, CompanyId = member.CompanyId, MemberRole = r.MemberRole, Position = r.Position ?? r.MemberRole.ToString() });
        await db.SaveChangesAsync(ct);
        return new CompanyMemberDto(user.Id, user.FullName, user.Email, r.MemberRole, r.Position ?? r.MemberRole.ToString());
    }
}
