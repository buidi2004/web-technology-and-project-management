using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.Services;

public sealed record AttachmentDto(Guid Id, string FileName, string Url, long SizeBytes, string Sha256, string Category);

/// <summary>Upload file theo yêu cầu phi chức năng: chỉ PDF/DOCX/JPG/PNG, CV ≤ 5MB, biểu mẫu ≤ 10MB, báo cáo ≤ 20MB.</summary>
public sealed class FileService(IAppDbContext db, ICurrentUserService me, IFileStorage storage)
{
    private static readonly Dictionary<string, (long Max, string[] Ext)> Rules = new(StringComparer.OrdinalIgnoreCase)
    {
        ["cv"] = (5 << 20, [".pdf", ".docx"]),
        ["acceptance"] = (5 << 20, [".pdf", ".jpg", ".jpeg", ".png"]),
        ["log"] = (5 << 20, [".pdf", ".docx", ".jpg", ".jpeg", ".png"]),
        ["report"] = (20 << 20, [".pdf", ".docx"]),
        ["proposal"] = (20 << 20, [".pdf", ".docx"]),
        ["evaluation"] = (5 << 20, [".pdf", ".jpg", ".jpeg", ".png"]),
        ["company"] = (5 << 20, [".pdf", ".jpg", ".jpeg", ".png"]),
        ["form"] = (10 << 20, [".pdf", ".docx"]),
    };

    public static bool IsAllowedCategory(string c) => !string.IsNullOrWhiteSpace(c) && Rules.ContainsKey(c.Trim());

    public static string ResolveContentType(string fileName) =>
        Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".json" => "application/json",
            _ => "application/octet-stream",
        };

    public async Task<AttachmentDto> UploadAsync(Stream content, string fileName, long length, string category, CancellationToken ct, bool anonymousOk = false)
    {
        var normalizedCategory = (category ?? string.Empty).Trim().ToLowerInvariant();
        if (!Rules.TryGetValue(normalizedCategory, out var rule))
            throw new BadRequestException("Loại tệp không hợp lệ");

        var safeName = Path.GetFileName((fileName ?? string.Empty).Replace('\\', '/').Trim());
        if (string.IsNullOrWhiteSpace(safeName))
            throw new BadRequestException("Tên tệp không hợp lệ");

        var ext = Path.GetExtension(safeName);
        if (string.IsNullOrWhiteSpace(ext) || !rule.Ext.Contains(ext, StringComparer.OrdinalIgnoreCase))
            throw new BadRequestException($"Chỉ chấp nhận định dạng: {string.Join(", ", rule.Ext)}");

        if (length <= 0)
            throw new BadRequestException("Tệp tải lên không được rỗng");
        if (length > rule.Max)
            throw new BadRequestException($"Dung lượng tối đa {rule.Max >> 20} MB");

        var uid = anonymousOk ? me.UserId ?? Guid.Empty : me.GetRequiredUserId();
        var f = await storage.SaveAsync(content, safeName, normalizedCategory, ct);
        if (f.SizeBytes <= 0)
            throw new BadRequestException("Tệp tải lên không được rỗng");
        if (f.SizeBytes > rule.Max)
            throw new BadRequestException($"Dung lượng tối đa {rule.Max >> 20} MB");

        var a = new Attachment
        {
            UploadedByUserId = uid,
            Category = normalizedCategory,
            FileName = safeName,
            StoredPath = f.StoredPath,
            ContentType = ResolveContentType(safeName),
            SizeBytes = f.SizeBytes,
            Sha256Hash = f.Sha256,
        };
        db.Attachments.Add(a);
        await db.SaveChangesAsync(ct);
        return new AttachmentDto(a.Id, a.FileName, $"/api/files/{a.Id}", a.SizeBytes, a.Sha256Hash, a.Category);
    }

    public async Task<(Stream Stream, string FileName)> OpenAsync(Guid id, CancellationToken ct)
    {
        var (stream, fileName, _) = await OpenWithContentTypeAsync(id, ct);
        return (stream, fileName);
    }

    public async Task<(Stream Stream, string FileName, string ContentType)> OpenWithContentTypeAsync(Guid id, CancellationToken ct)
    {
        var a = Guard.Found(await db.Attachments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct), "Tệp");
        await AuthorizeReadAsync(a, ct);
        var contentType = string.IsNullOrWhiteSpace(a.ContentType) || a.ContentType == "application/octet-stream"
            ? ResolveContentType(a.FileName)
            : a.ContentType;
        return (storage.Open(a.StoredPath), a.FileName, contentType);
    }

    public async Task<Attachment> GetAsync(Guid id, string? category, CancellationToken ct)
    {
        var a = Guard.Found(await db.Attachments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct), "Tệp đính kèm");
        if (category is not null && !a.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
            throw new BadRequestException("Tệp đính kèm không đúng loại");
        return a;
    }

    private async Task AuthorizeReadAsync(Attachment a, CancellationToken ct)
    {
        var uid = me.GetRequiredUserId();

        // Giáo vụ / Quản trị viên được tra cứu toàn bộ tệp phục vụ hậu kiểm & duyệt hồ sơ.
        if (me.Role == Role.Admin)
            return;

        // Biểu mẫu khoa ban hành công khai cho mọi vai trò đã đăng nhập.
        if (a.Category.Equals("form", StringComparison.OrdinalIgnoreCase))
            return;

        // Chủ sở hữu trực tiếp tải lên tệp luôn có quyền truy cập tệp của mình.
        if (a.UploadedByUserId != Guid.Empty && a.UploadedByUserId == uid)
            return;

        var url = $"/api/files/{a.Id}";

        if (me.Role == Role.Student)
        {
            var canReadOwnRecord = await db.Internships.AsNoTracking().AnyAsync(
                i => i.StudentId == uid && (
                    i.AcceptanceLetterUrl == url
                    || i.WeeklyLogs.Any(l => l.AttachmentUrl == url)
                    || i.Reports.Any(r => r.FileUrl == url)
                    || (i.IsScorePublished && i.Evaluations.Any(e => e.SignedFileUrl == url))
                    || i.BlockchainRecords.Any(b => b.FileUrl == url)),
                ct);
            if (canReadOwnRecord) return;
        }
        else if (me.Role == Role.Lecturer)
        {
            var canReadSupervised = await db.Internships.AsNoTracking().AnyAsync(
                i => (i.LecturerId == uid || i.ReviewerId == uid) && (
                    i.AcceptanceLetterUrl == url
                    || i.Student.CvUrl == url
                    || i.WeeklyLogs.Any(l => l.AttachmentUrl == url)
                    || i.Reports.Any(r => r.FileUrl == url)
                    || i.Evaluations.Any(e => e.SignedFileUrl == url)
                    || i.BlockchainRecords.Any(b => b.FileUrl == url)),
                ct);
            if (canReadSupervised) return;
        }
        else if (me.Role == Role.CompanyMember)
        {
            var companyIds = await db.CompanyMembers.AsNoTracking()
                .Where(m => m.UserId == uid)
                .Select(m => m.CompanyId)
                .ToListAsync(ct);

            if (companyIds.Count > 0)
            {
                var ownCompanyDoc = await db.Companies.AsNoTracking()
                    .AnyAsync(c => companyIds.Contains(c.Id) && c.ProofDocumentUrl == url, ct);
                if (ownCompanyDoc) return;

                var applicantCv = await db.Applications.AsNoTracking()
                    .AnyAsync(ap => companyIds.Contains(ap.JobPost.CompanyId)
                        && ap.CvUrl == url
                        && ap.Student.CvShareConsent
                        && ap.Status != ApplicationStatus.Withdrawn
                        && ap.Status != ApplicationStatus.Rejected
                        && ap.Status != ApplicationStatus.Expired
                        && ap.JobPost.Company.VerifyStatus != CompanyVerifyStatus.Locked, ct);
                if (applicantCv) return;

                var internDoc = await db.Internships.AsNoTracking().AnyAsync(
                    i => i.CompanyId != null
                        && companyIds.Contains(i.CompanyId.Value)
                        && i.Status != InternshipStatus.Draft
                        && (i.AcceptanceLetterUrl == url
                            || i.Student.CvUrl == url
                            || i.WeeklyLogs.Any(l => l.AttachmentUrl == url)
                            || i.Reports.Any(r => r.FileUrl == url)
                            || i.Evaluations.Any(e => e.SignedFileUrl == url)
                            || i.BlockchainRecords.Any(b => b.FileUrl == url)),
                    ct);
                if (internDoc) return;
            }
        }

        throw new ForbiddenException("Bạn không có quyền truy cập tệp đính kèm này");
    }
}
