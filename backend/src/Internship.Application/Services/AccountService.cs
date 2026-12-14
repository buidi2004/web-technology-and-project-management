using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.Services;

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
        if (rows.Count == 0)
            return new ImportResult(0, 0, [], "Mật khẩu mặc định: <MSSV>@123");

        var candidates = rows
            .Select(r => (Row: r, Email: r.Email.Trim().ToLowerInvariant(), Code: r.StudentCode.Trim()))
            .ToList();

        // Kiểm tra trùng hàng loạt (2 truy vấn) thay vì 2 truy vấn cho mỗi dòng import.
        var emails = candidates.Select(c => c.Email).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var codes = candidates.Select(c => c.Code).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var existingEmails = (await db.Users.Where(u => emails.Contains(u.Email)).Select(u => u.Email).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var existingCodes = (await db.Students.Where(s => codes.Contains(s.StudentCode)).Select(s => s.StudentCode).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        int created = 0, skipped = 0;
        var errors = new List<string>();
        foreach (var c in candidates)
        {
            if (existingEmails.Contains(c.Email) || existingCodes.Contains(c.Code))
            {
                skipped++;
                errors.Add($"{c.Code}: đã tồn tại");
                continue;
            }

            var r = c.Row;
            var user = new User
            {
                Email = c.Email, Username = c.Code.ToLowerInvariant(), FullName = r.FullName, Role = Role.Student,
                PasswordHash = hasher.Hash(c.Code + "@123")
            };
            db.Users.Add(user);
            db.Students.Add(new StudentProfile
            {
                User = user, StudentCode = c.Code, ClassName = r.ClassName, Major = r.Major, Credits = r.Credits,
                HasPassedTtcs = r.HasPassedTtcs
            });
            existingEmails.Add(c.Email);
            existingCodes.Add(c.Code);
            created++;
        }
        notifier.Audit("ImportStudents", "User", "bulk", newValues: new { created, skipped });
        await db.SaveChangesAsync(ct);
        return new ImportResult(created, skipped, errors, "Mật khẩu mặc định: <MSSV>@123");
    }

    public async Task<ImportResult> ImportLecturersAsync(IReadOnlyList<ImportLecturerRow> rows, CancellationToken ct)
    {
        if (rows.Count == 0)
            return new ImportResult(0, 0, [], "Mật khẩu mặc định: <Mã GV>@123");

        var candidates = rows
            .Select(r => (Row: r, Email: r.Email.Trim().ToLowerInvariant(), Code: r.LecturerCode.Trim()))
            .ToList();

        var emails = candidates.Select(c => c.Email).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var codes = candidates.Select(c => c.Code).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var existingEmails = (await db.Users.Where(u => emails.Contains(u.Email)).Select(u => u.Email).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var existingCodes = (await db.Lecturers.Where(s => codes.Contains(s.LecturerCode)).Select(s => s.LecturerCode).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        int created = 0, skipped = 0;
        var errors = new List<string>();
        foreach (var c in candidates)
        {
            if (existingEmails.Contains(c.Email) || existingCodes.Contains(c.Code))
            {
                skipped++;
                errors.Add($"{c.Code}: đã tồn tại");
                continue;
            }

            var r = c.Row;
            var user = new User
            {
                Email = c.Email, Username = c.Code.ToLowerInvariant(), FullName = r.FullName, Role = Role.Lecturer,
                PasswordHash = hasher.Hash(c.Code + "@123")
            };
            db.Users.Add(user);
            db.Lecturers.Add(new LecturerProfile
            {
                User = user, LecturerCode = c.Code, Department = r.Department, Specialization = r.Specialization,
                MaxStudents = r.MaxStudents ?? 15
            });
            existingEmails.Add(c.Email);
            existingCodes.Add(c.Code);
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
