using System.Text.RegularExpressions;
using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.Services;

public sealed record LoginRequest(string Identifier, string Password);
public sealed record CompanyReview(string Name, string TaxCode, CompanyVerifyStatus Status, string? Note);
public sealed record ResubmitCompanyRequest(string Identifier, string Password, string ProofDocumentUrl);
public sealed record RegisterCompanyRequest(
    string TaxCode, string Name, string Address, string RepresentativeName, string ContactEmail,
    string? ContactPhone, string? Industry, string? ProofDocumentUrl,
    string FullName, string Email, string Password, string? Position, string? Website = null, string? Description = null);
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public sealed record UserInfo(Guid Id, string Email, string Username, string FullName, string? Phone, Role Role,
    UserStatus Status, StudentInfo? Student, LecturerInfo? Lecturer, CompanyInfo? Company);
public sealed record StudentInfo(string StudentCode, string ClassName, string Major, int Credits, bool HasPassedTtcs,
    string? Skills, string? Bio, string? CvUrl, bool CvShareConsent, string? CvFileName = null);
public sealed record LecturerInfo(string LecturerCode, string Department, string? Specialization, int MaxStudents);
public sealed record CompanyInfo(Guid Id, string Name, CompanyMemberRole MemberRole, CompanyVerifyStatus VerifyStatus);
public sealed record AuthResult(string AccessToken, DateTime ExpiresAt, UserInfo User);

public sealed class AuthService(IAppDbContext db, IPasswordHasher hasher, IJwtService jwt,
    ICurrentUserService me, Notifier notifier, TimeProvider clock)
{
    private const int MaxFailed = 5;
    private static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(15);
    private static readonly Regex Email = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    public async Task<AuthResult> LoginAsync(LoginRequest req, CancellationToken ct)
    {
        var user = await CheckCredentialsAsync(req, ct);
        if (user.Status == UserStatus.PendingVerification)
            throw new ForbiddenException("Tài khoản chưa được kích hoạt. Chọn Tra cứu hồ sơ doanh nghiệp để xem kết quả và bổ sung giấy tờ.");

        var token = jwt.Create(user);
        return new AuthResult(token.AccessToken, token.ExpiresAt, await BuildInfoAsync(user.Id, ct));
    }

    private async Task<User> CheckCredentialsAsync(LoginRequest req, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.Identifier) || string.IsNullOrEmpty(req.Password))
            throw new UnauthorizedException("Tài khoản hoặc mật khẩu không đúng");
        var id = req.Identifier.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == id || u.Username == id, ct)
            ?? throw new UnauthorizedException("Tài khoản hoặc mật khẩu không đúng");
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                await ValidateCredentialsAsync(user, req.Password, ct);
                return user;
            }
            catch (DbUpdateConcurrencyException) when (attempt < 4)
            {
                await db.Users.Entry(user).ReloadAsync(ct);
                if (db.Users.Entry(user).State == EntityState.Detached)
                    throw new UnauthorizedException("Tài khoản hoặc mật khẩu không đúng");
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new UnauthorizedException("Tài khoản vừa thay đổi, vui lòng đăng nhập lại");
            }
        }
    }

    private async Task ValidateCredentialsAsync(User user, string password, CancellationToken ct)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        if (user.LockoutEndUtc > now)
            throw new UnauthorizedException("Tài khoản bị khóa tạm thời do đăng nhập sai nhiều lần");

        if (!hasher.Verify(user.PasswordHash, password))
        {
            user.FailedLoginCount++;
            if (user.FailedLoginCount >= MaxFailed)
            {
                user.LockoutEndUtc = now.Add(LockDuration);
                user.FailedLoginCount = 0;
            }
            await db.SaveChangesAsync(ct);
            throw new UnauthorizedException("Tài khoản hoặc mật khẩu không đúng");
        }

        if (user.Status == UserStatus.Locked || user.Status == UserStatus.Inactive)
            throw new ForbiddenException("Tài khoản đã bị khóa hoặc ngừng hoạt động");

        if (user.FailedLoginCount != 0 || user.LockoutEndUtc is not null)
        {
            user.FailedLoginCount = 0;
            user.LockoutEndUtc = null;
            await db.SaveChangesAsync(ct);
        }

    }

    // Xác thực lại khi gửi, không cấp JWT và không nhận mã doanh nghiệp từ trình duyệt.
    private async Task<(User Owner, Company Company)> ReviewOwnerAsync(LoginRequest req, CancellationToken ct)
    {
        var owner = await CheckCredentialsAsync(req, ct);
        if (owner.Role != Role.CompanyMember || owner.Status != UserStatus.PendingVerification)
            throw new ForbiddenException("Tài khoản không có hồ sơ chờ xét duyệt. Nếu đã được kích hoạt, vui lòng đăng nhập.");
        var company = await db.CompanyMembers
            .Where(m => m.UserId == owner.Id && m.MemberRole == CompanyMemberRole.Admin)
            .Select(m => m.Company).SingleOrDefaultAsync(ct);
        if (company is null || company.VerifyStatus is not (CompanyVerifyStatus.Pending or CompanyVerifyStatus.Rejected))
            throw new ForbiddenException("Hồ sơ không thuộc diện bổ sung. Vui lòng liên hệ Giáo vụ.");
        return (owner, company);
    }

    public async Task<CompanyReview> CompanyReviewAsync(LoginRequest req, CancellationToken ct)
    {
        var (_, company) = await ReviewOwnerAsync(req, ct);
        return new(company.Name, company.TaxCode, company.VerifyStatus, company.VerifyNote);
    }

    public async Task<CompanyReview> ResubmitCompanyAsync(ResubmitCompanyRequest req, CancellationToken ct)
    {
        var (owner, company) = await ReviewOwnerAsync(new(req.Identifier, req.Password), ct);
        if (company.VerifyStatus != CompanyVerifyStatus.Rejected)
            throw new ConflictException("Hồ sơ đang chờ duyệt, không thể nộp lại.");
        var proof = await RecruitmentAccess.FileAsync(db, req.ProofDocumentUrl ?? "", "company", Guid.Empty, ct);
        var old = new { company.VerifyStatus, company.ProofDocumentUrl };
        proof.UploadedByUserId = owner.Id;
        company.ProofDocumentUrl = $"/api/files/{proof.Id}";
        company.VerifyStatus = CompanyVerifyStatus.Pending;
        company.VerifyNote = null;
        company.VerifiedAt = null;
        company.VerifiedByUserId = null;
        company.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        notifier.Audit("ResubmitCompany", "Company", company.Id, old,
            new { company.VerifyStatus, company.ProofDocumentUrl }, actor: owner);
        notifier.Notify(owner.Id, "Đã nhận giấy tờ bổ sung", "Hồ sơ đang chờ Giáo vụ xét duyệt lại.",
            "CompanyResubmitted", company.Id.ToString());
        await notifier.NotifyRoleAsync(Role.Admin, "Hồ sơ doanh nghiệp cần duyệt lại",
            $"{company.Name} đã bổ sung giấy tờ.", "CompanyResubmitted", company.Id.ToString(), ct);
        await db.SaveChangesAsync(ct);
        return new(company.Name, company.TaxCode, company.VerifyStatus, null);
    }

    /// <summary>UC-NTD-01: đăng ký doanh nghiệp, chờ Giáo vụ duyệt.</summary>
    public async Task<Guid> RegisterCompanyAsync(RegisterCompanyRequest r, CancellationToken ct)
    {
        var taxCode = (r.TaxCode ?? "").Trim();
        var email = (r.Email ?? "").Trim().ToLowerInvariant();
        var password = r.Password ?? "";
        Guard.Require(Regex.IsMatch(taxCode, @"^[0-9]{10}([0-9]{3})?$"), "Mã số thuế phải gồm 10 hoặc 13 chữ số");
        Guard.Require(email.Length <= 100 && Email.IsMatch(email) && Email.IsMatch(r.ContactEmail?.Trim() ?? ""), "Email không hợp lệ");
        Guard.Require(!string.IsNullOrWhiteSpace(r.Name) && !string.IsNullOrWhiteSpace(r.Address), "Thiếu tên hoặc địa chỉ doanh nghiệp");
        Guard.Require(!string.IsNullOrWhiteSpace(r.RepresentativeName) && !string.IsNullOrWhiteSpace(r.FullName)
            && r.FullName.Length <= 200, "Thiếu người đại diện hoặc tên tài khoản không hợp lệ");
        Guard.Require(password.Length >= 8, "Mật khẩu tối thiểu 8 ký tự");

        if (await db.Companies.AnyAsync(c => c.TaxCode == taxCode, ct))
            throw new ConflictException("Mã số thuế đã tồn tại, vui lòng liên hệ quản trị viên của doanh nghiệp đó");
        if (await db.Users.AnyAsync(u => u.Email == email || u.Username == email, ct))
            throw new ConflictException("Email đã được sử dụng");

        RecruitmentAccess.CheckWebUrl(r.Website);
        var company = new Company
        {
            TaxCode = taxCode, Name = r.Name.Trim(), Address = r.Address.Trim(), Industry = r.Industry,
            RepresentativeName = r.RepresentativeName?.Trim() ?? "", ContactEmail = r.ContactEmail?.Trim() ?? email, ContactPhone = r.ContactPhone,
            Website = r.Website, Description = r.Description
        };
        var user = new User
        {
            Email = email, Username = email, FullName = r.FullName?.Trim() ?? "", Role = Role.CompanyMember,
            Status = UserStatus.PendingVerification, PasswordHash = hasher.Hash(password)
        };
        if (string.IsNullOrWhiteSpace(r.ProofDocumentUrl))
            throw new BadRequestException("Vui lòng đính kèm giấy tờ chứng minh doanh nghiệp");
        var proof = await RecruitmentAccess.FileAsync(db, r.ProofDocumentUrl, "company", Guid.Empty, ct);
        proof.UploadedByUserId = user.Id;
        company.ProofDocumentUrl = $"/api/files/{proof.Id}";
        db.Companies.Add(company);
        db.Users.Add(user);
        db.CompanyMembers.Add(new CompanyMember
        {
            User = user, Company = company, MemberRole = CompanyMemberRole.Admin, Position = r.Position ?? "Đại diện"
        });
        notifier.Notify(user.Id, "Đã nhận hồ sơ doanh nghiệp", "Hồ sơ đang chờ Giáo vụ xác thực.",
            "CompanyRegistered", company.Id.ToString());
        await notifier.NotifyRoleAsync(Role.Admin, "Doanh nghiệp mới chờ duyệt", $"{company.Name} vừa đăng ký tài khoản.",
            "CompanyRegistered", company.Id.ToString(), ct);
        await db.SaveChangesAsync(ct);
        return company.Id;
    }

    public async Task<UserInfo> MeAsync(CancellationToken ct) => await BuildInfoAsync(me.GetRequiredUserId(), ct);

    public async Task ChangePasswordAsync(ChangePasswordRequest r, CancellationToken ct)
    {
        var user = await db.Users.FirstAsync(u => u.Id == me.GetRequiredUserId(), ct);
        if (string.IsNullOrEmpty(r.CurrentPassword) || !hasher.Verify(user.PasswordHash, r.CurrentPassword))
            throw new BadRequestException("Mật khẩu hiện tại không đúng");
        Guard.Require(r.NewPassword is { Length: >= 8 and <= 128 }, "Mật khẩu mới phải có từ 8 đến 128 ký tự");
        user.PasswordHash = hasher.Hash(r.NewPassword);
        user.MarkCredentialsChanged(clock.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync(ct);
    }

    public async Task<UserInfo> BuildInfoAsync(Guid userId, CancellationToken ct)
    {
        var u = await db.Users.AsNoTracking()
            .Include(x => x.StudentProfile).Include(x => x.LecturerProfile)
            .Include(x => x.CompanyMember!).ThenInclude(m => m.Company)
            .FirstOrDefaultAsync(x => x.Id == userId, ct) ?? throw new NotFoundException("Người dùng không tồn tại");
        var s = u.StudentProfile;
        var l = u.LecturerProfile;
        var c = u.CompanyMember;
        string? cvFileName = null;
        const string filePrefix = "/api/files/";
        if (s?.CvUrl is { } cvUrl && cvUrl.StartsWith(filePrefix, StringComparison.Ordinal) &&
            Guid.TryParseExact(cvUrl[filePrefix.Length..], "D", out var fileId))
        {
            cvFileName = await db.Attachments.AsNoTracking()
                .Where(file => file.Id == fileId && file.UploadedByUserId == u.Id && file.Category == "cv")
                .Select(file => file.FileName).SingleOrDefaultAsync(ct);
        }
        return new UserInfo(u.Id, u.Email, u.Username, u.FullName, u.Phone, u.Role, u.Status,
            s is null ? null : new StudentInfo(s.StudentCode, s.ClassName, s.Major, s.Credits, s.HasPassedTtcs, s.Skills, s.Bio, s.CvUrl, s.CvShareConsent, cvFileName),
            l is null ? null : new LecturerInfo(l.LecturerCode, l.Department, l.Specialization, l.MaxStudents),
            c is null ? null : new CompanyInfo(c.CompanyId, c.Company.Name, c.MemberRole, c.Company.VerifyStatus));
    }
}
