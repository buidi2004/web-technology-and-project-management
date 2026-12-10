using Ctxh.Application.Abstractions;
using Ctxh.Domain.Entities;
using Ctxh.Domain.Enums;
using Ctxh.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Ctxh.Application.Services;

public sealed record ImportStudentRow(string StudentCode, string FullName, string Email, string ClassName, string Major, int Credits, bool HasPassedTtcs);
public sealed record ImportLecturerRow(string LecturerCode, string FullName, string Email, string Department, string? Specialization, int? MaxStudents);
public sealed record ImportResult(int Created, int Skipped, IReadOnlyList<string> Errors, string DefaultPasswordHint);
public sealed record UpdateStudentProfileRequest(string? Phone, string? Skills, string? Bio, string? CvUrl, bool? CvShareConsent);
public sealed record UserListItem(Guid Id, string Email, string FullName, Role Role, UserStatus Status, DateTime CreatedAt);

/// <summary>AD-01: quản lý tài khoản, import SV/GV; SV-02: hồ sơ & CV.</summary>
public sealed class AccountService(IAppDbContext db, ICurrentUserService me, IPasswordHasher hasher, Notifier notifier)
{
    public async Task<ImportResult> ImportStudentsAsync(IReadOnlyList<ImportStudentRow> rows, CancellationToken ct)
    {
        int created = 0, skipped = 0;
        var errors = new List<string>();
        foreach (var r in rows)
        {
            var email = r.Email.Trim().ToLowerInvariant();
            var code = r.StudentCode.Trim();
            if (await db.Users.AnyAsync(u => u.Email == email, ct) || await db.Students.AnyAsync(s => s.StudentCode == code, ct))
            { skipped++; errors.Add($"{code}: đã tồn tại"); continue; }
            var user = new User
            {
                Email = email, Username = code.ToLowerInvariant(), FullName = r.FullName, Role = Role.Student,
                PasswordHash = hasher.Hash(code + "@123")
            };
            db.Users.Add(user);
            db.Students.Add(new StudentProfile
            {
                User = user, StudentCode = code, ClassName = r.ClassName, Major = r.Major, Credits = r.Credits,
                HasPassedTtcs = r.HasPassedTtcs
            });
            created++;
        }
        notifier.Audit("ImportStudents", "User", "bulk", newValues: new { created, skipped });
        await db.SaveChangesAsync(ct);
        return new ImportResult(created, skipped, errors, "Mật khẩu mặc định: <MSSV>@123");
    }

    public async Task<ImportResult> ImportLecturersAsync(IReadOnlyList<ImportLecturerRow> rows, CancellationToken ct)
    {
        int created = 0, skipped = 0;
        var errors = new List<string>();
        foreach (var r in rows)
        {
            var email = r.Email.Trim().ToLowerInvariant();
            var code = r.LecturerCode.Trim();
            if (await db.Users.AnyAsync(u => u.Email == email, ct) || await db.Lecturers.AnyAsync(s => s.LecturerCode == code, ct))
            { skipped++; errors.Add($"{code}: đã tồn tại"); continue; }
            var user = new User
            {
                Email = email, Username = code.ToLowerInvariant(), FullName = r.FullName, Role = Role.Lecturer,
                PasswordHash = hasher.Hash(code + "@123")
            };
            db.Users.Add(user);
            db.Lecturers.Add(new LecturerProfile
            {
                User = user, LecturerCode = code, Department = r.Department, Specialization = r.Specialization,
                MaxStudents = r.MaxStudents ?? 15
            });
            created++;
        }
        notifier.Audit("ImportLecturers", "User", "bulk", newValues: new { created, skipped });
        await db.SaveChangesAsync(ct);
        return new ImportResult(created, skipped, errors, "Mật khẩu mặc định: <Mã GV>@123");
    }

    public Task<PagedResult<UserListItem>> ListUsersAsync(Role? role, string? q, int page, int pageSize, CancellationToken ct)
    {
        var query = db.Users.AsNoTracking().AsQueryable();
        if (role.HasValue) query = query.Where(u => u.Role == role);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(u => u.Email.Contains(q) || u.FullName.Contains(q));
        return query.OrderBy(u => u.FullName)
            .Select(u => new UserListItem(u.Id, u.Email, u.FullName, u.Role, u.Status, u.CreatedAt))
            .ToPagedAsync(page, pageSize, ct);
    }

    public async Task SetStatusAsync(Guid userId, UserStatus status, CancellationToken ct)
    {
        var user = Guard.Found(await db.Users.FindAsync([userId], ct), "Người dùng");
        if (user.Id == me.UserId) throw new BadRequestException("Không thể tự thay đổi trạng thái tài khoản của mình");
        var old = user.Status;
        user.Status = status;
        notifier.Audit("SetUserStatus", "User", user.Id, new { old }, new { status });
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateStudentProfileAsync(UpdateStudentProfileRequest r, CancellationToken ct)
    {
        var id = me.GetRequiredUserId();
        var user = await db.Users.Include(u => u.StudentProfile).FirstAsync(u => u.Id == id, ct);
        var p = user.StudentProfile ?? throw new ForbiddenException("Chỉ sinh viên mới có hồ sơ này");
        if (r.Phone is not null) user.Phone = r.Phone;
        if (r.Skills is not null) p.Skills = r.Skills;
        if (r.Bio is not null) p.Bio = r.Bio;
        if (r.CvUrl is not null) p.CvUrl = r.CvUrl;
        if (r.CvShareConsent.HasValue) p.CvShareConsent = r.CvShareConsent.Value;
        p.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
    }
}
