using System.Net.Mail;
using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.Services;

public sealed record ImportStudentRow(string StudentCode, string FullName, string Email, string ClassName, string Major, int Credits, bool HasPassedTtcs);
public sealed record ImportLecturerRow(string LecturerCode, string FullName, string Email, string Department, string? Specialization, int? MaxStudents);
public sealed record ImportResult(int Created, int Skipped, IReadOnlyList<string> Errors, string DefaultPasswordHint, int Failed = 0);
public sealed record UpdateStudentProfileRequest(string? Phone, string? Skills, string? Bio, string? CvUrl, bool? CvShareConsent);
public sealed record UserListItem(Guid Id, string Email, string FullName, Role Role, UserStatus Status, DateTime CreatedAt, string Username = "");

/// <summary>AD-01: quản lý tài khoản, import SV/GV; SV-02: hồ sơ & CV.</summary>
public sealed class AccountService(IAppDbContext db, ICurrentUserService me, IPasswordHasher hasher, Notifier notifier, TimeProvider clock)
{
    public Task<ImportResult> ImportStudentsAsync(IReadOnlyList<ImportStudentRow> rows, CancellationToken ct) =>
        ImportAsync(rows.Select((row, index) => new ImportCandidate(
            index + 1, row?.StudentCode, row?.Email, row?.FullName,
            row is not null && !string.IsNullOrWhiteSpace(row.ClassName) &&
            !string.IsNullOrWhiteSpace(row.Major) && row.Credits >= 0,
            user => db.Students.Add(new StudentProfile
            {
                User = user, StudentCode = row!.StudentCode.Trim(), ClassName = row.ClassName.Trim(),
                Major = row.Major.Trim(), Credits = row.Credits, HasPassedTtcs = row.HasPassedTtcs
            }))).ToList(), Role.Student, "ImportStudents", "Mật khẩu mặc định: <MSSV>@123", ct);

    public Task<ImportResult> ImportLecturersAsync(IReadOnlyList<ImportLecturerRow> rows, CancellationToken ct) =>
        ImportAsync(rows.Select((row, index) => new ImportCandidate(
            index + 1, row?.LecturerCode, row?.Email, row?.FullName,
            row is not null && !string.IsNullOrWhiteSpace(row.Department) && (row.MaxStudents is null or > 0),
            user => db.Lecturers.Add(new LecturerProfile
            {
                User = user, LecturerCode = row!.LecturerCode.Trim(), Department = row.Department.Trim(),
                Specialization = row.Specialization?.Trim(), MaxStudents = row.MaxStudents ?? 15
            }))).ToList(), Role.Lecturer, "ImportLecturers", "Mật khẩu mặc định: <Mã GV>@123", ct);

    private sealed record ImportCandidate(int Line, string? Code, string? Email, string? Name, bool ValidProfile, Action<User> AddProfile);

    private async Task<ImportResult> ImportAsync(IReadOnlyList<ImportCandidate> rows, Role role,
        string action, string hint, CancellationToken ct)
    {
        var errors = new List<string>();
        var candidates = new List<(ImportCandidate Row, string Code, string Email, string Name)>();
        foreach (var row in rows)
        {
            var code = row.Code?.Trim() ?? "";
            var email = row.Email?.Trim().ToLowerInvariant() ?? "";
            var name = row.Name?.Trim() ?? "";
            if (code.Length is < 1 or > 50 || name.Length is < 1 or > 200 ||
                email.Length > 200 || !MailAddress.TryCreate(email, out var parsed) ||
                parsed.Address != email || !row.ValidProfile)
            {
                errors.Add($"Dòng {row.Line}: mã, email, họ tên hoặc thông tin hồ sơ không hợp lệ");
                continue;
            }
            candidates.Add((row, code, email, name));
        }

        var failed = errors.Count;
        var identifiers = candidates.SelectMany(c => new[] { c.Email, c.Code.ToLowerInvariant() })
            .Distinct(StringComparer.OrdinalIgnoreCase);
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var keys in identifiers.Chunk(500))
        {
            var existing = await db.Users.AsNoTracking()
                .Where(u => keys.Contains(u.Email) || keys.Contains(u.Username))
                .Select(u => new { u.Email, u.Username }).ToListAsync(ct);
            foreach (var user in existing)
            {
                used.Add(user.Email);
                used.Add(user.Username);
            }
            var profileCodes = role == Role.Student
                ? await db.Students.Where(s => keys.Contains(s.StudentCode.ToLower())).Select(s => s.StudentCode).ToListAsync(ct)
                : await db.Lecturers.Where(l => keys.Contains(l.LecturerCode.ToLower())).Select(l => l.LecturerCode).ToListAsync(ct);
            used.UnionWith(profileCodes);
        }

        int created = 0, skipped = 0;
        foreach (var candidate in candidates)
        {
            if (used.Contains(candidate.Email) || used.Contains(candidate.Code))
            {
                skipped++;
                errors.Add($"Dòng {candidate.Row.Line} ({candidate.Code}): tài khoản hoặc mã đã tồn tại");
                continue;
            }

            var user = new User
            {
                Email = candidate.Email, Username = candidate.Code.ToLowerInvariant(),
                FullName = candidate.Name, Role = role, PasswordHash = hasher.Hash(candidate.Code + "@123")
            };
            db.Users.Add(user);
            candidate.Row.AddProfile(user);
            used.Add(candidate.Email);
            used.Add(candidate.Code);
            created++;
        }

        if (rows.Count > 0)
        {
            notifier.Audit(action, "User", "bulk", newValues: new { created, skipped, failed });
            await db.SaveChangesAsync(ct);
        }
        return new ImportResult(created, skipped, errors, hint, failed);
    }
    public Task<PagedResult<UserListItem>> ListUsersAsync(Role? role, string? q, int page, int pageSize, CancellationToken ct, UserStatus? status = null)
    {
        var query = db.Users.AsNoTracking().AsQueryable();
        if (role.HasValue) query = query.Where(u => u.Role == role);
        if (status.HasValue) query = query.Where(u => u.Status == status);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var keyword = q.Trim();
            query = query.Where(u => u.Email.Contains(keyword) || u.Username.Contains(keyword) || u.FullName.Contains(keyword));
        }
        return query.OrderBy(u => u.FullName).ThenBy(u => u.Id)
            .Select(u => new UserListItem(u.Id, u.Email, u.FullName, u.Role, u.Status, u.CreatedAt, u.Username))
            .ToPagedAsync(page, pageSize, ct);
    }

    public async Task SetStatusAsync(Guid userId, UserStatus status, CancellationToken ct)
    {
        var user = Guard.Found(await db.Users.FindAsync([userId], ct), "Người dùng");
        if (user.Id == me.UserId) throw new BadRequestException("Không thể tự thay đổi trạng thái tài khoản của mình");
        Guard.Require(status is UserStatus.Active or UserStatus.Locked or UserStatus.Inactive, "Trạng thái không hợp lệ");
        var old = user.Status;
        if (old == UserStatus.PendingVerification) throw new ConflictException("Duyệt tài khoản tại màn hình xác thực doanh nghiệp");
        var hasTempLockout = user.FailedLoginCount > 0 || user.LockoutEndUtc is not null;
        if (old == status && !(status == UserStatus.Active && hasTempLockout)) return;
        user.Status = status;
        user.MarkCredentialsChanged(clock.GetUtcNow().UtcDateTime);
        if (status == UserStatus.Active)
        {
            user.FailedLoginCount = 0;
            user.LockoutEndUtc = null;
        }
        notifier.Audit(old == status ? "UnlockBruteForceLockout" : "SetUserStatus", "User", user.Id, new { old }, new { status });
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateStudentProfileAsync(UpdateStudentProfileRequest r, CancellationToken ct)
    {
        var id = me.GetRequiredUserId();
        var user = await db.Users.Include(u => u.StudentProfile).FirstAsync(u => u.Id == id, ct);
        var p = user.StudentProfile ?? throw new ForbiddenException("Chỉ sinh viên mới có hồ sơ này");
        if (r.CvUrl is not null)
        {
            var url = r.CvUrl.Trim();
            p.CvUrl = url.Length == 0 ? null : $"/api/files/{(await RecruitmentAccess.FileAsync(db, url, "cv", id, ct)).Id}";
        }
        if (r.Phone is not null)
        {
            var phone = r.Phone.Trim();
            Guard.Require(phone.Length <= 30, "Số điện thoại tối đa 30 ký tự");
            user.Phone = phone.Length == 0 ? null : phone;
        }
        if (r.Skills is not null)
        {
            Guard.Require(r.Skills.Length <= 1000, "Kỹ năng tối đa 1000 ký tự");
            p.Skills = r.Skills.Trim();
        }
        if (r.Bio is not null)
        {
            Guard.Require(r.Bio.Length <= 2000, "Giới thiệu bản thân tối đa 2000 ký tự");
            p.Bio = r.Bio.Trim();
        }
        if (r.CvShareConsent.HasValue) p.CvShareConsent = r.CvShareConsent.Value;
        p.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
    }
}
