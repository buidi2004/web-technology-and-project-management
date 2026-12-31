using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.Services;

public sealed record AttachmentDto(Guid Id, string FileName, string Url, long SizeBytes, string Sha256, string Category);

/// <summary>Upload file theo yêu cầu phi chức năng: chỉ PDF/DOCX/JPG/PNG, CV ≤ 5MB, biểu mẫu ≤ 10MB, báo cáo ≤ 20MB.</summary>
public sealed class FileService(IAppDbContext db, ICurrentUserService me, IFileStorage storage, InternshipService internships)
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
        var uid = anonymousOk && normalizedCategory == "company" ? me.UserId ?? Guid.Empty : me.GetRequiredUserId();
        if (normalizedCategory == "company")
        {
            // Reject mislabeled anonymous uploads before writing anything to storage.
            var header = new byte[8];
            if (!content.CanSeek || await content.ReadAtLeastAsync(header, header.Length, false, ct) < header.Length)
                throw new BadRequestException("Tệp giấy phép không hợp lệ");
            content.Position = 0;
            var valid = ext.ToLowerInvariant() switch
            {
                ".pdf" => header.AsSpan().StartsWith("%PDF-"u8),
                ".jpg" or ".jpeg" => header is [0xff, 0xd8, 0xff, ..],
                ".png" => header is [0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a],
                _ => false
            };
            Guard.Require(valid, "Nội dung tệp không khớp định dạng giấy phép");
        }
        await using var bounded = new BoundedReadStream(content, rule.Max);
        var f = await storage.SaveAsync(bounded, safeName, normalizedCategory, ct);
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
        var uid = me.GetRequiredUserId();
        var isCv = a.Category.Equals("cv", StringComparison.OrdinalIgnoreCase);
        if (a.UploadedByUserId != uid && (isCv || me.Role != Role.Admin) &&
            !await CanReadLinkedFileAsync(a.Category, $"/api/files/{id}", a.UploadedByUserId, uid, ct))
            throw new ForbiddenException("Bạn không có quyền tải tệp này");
        var contentType = string.IsNullOrWhiteSpace(a.ContentType) || a.ContentType == "application/octet-stream"
            ? ResolveContentType(a.FileName)
            : a.ContentType;
        Stream stream;
        try
        {
            stream = storage.Open(a.StoredPath);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new NotFoundException("Tệp vật lý không còn tồn tại trên máy chủ");
        }
        return (stream, a.FileName, contentType);
    }

    private async Task<bool> CanReadLinkedFileAsync(string category, string url, Guid uploaderId, Guid uid, CancellationToken ct)
    {
        switch (category.ToLowerInvariant())
        {
            case "acceptance":
                return await HasInternshipAccessAsync(
                    db.Internships.AsNoTracking().Where(x => x.AcceptanceLetterUrl == url).Select(x => x.Id), ct);
            case "log":
                return await HasInternshipAccessAsync(
                    db.WeeklyLogs.AsNoTracking().Where(x => x.AttachmentUrl == url).Select(x => x.InternshipId), ct);
            case "proposal":
                return await HasInternshipAccessAsync(
                    db.Reports.AsNoTracking().Where(x => x.FileUrl == url && x.Type == ReportType.Proposal).Select(x => x.InternshipId), ct);
            case "report":
                return await HasInternshipAccessAsync(
                    db.Reports.AsNoTracking().Where(x => x.FileUrl == url && x.Type == ReportType.FinalReport).Select(x => x.InternshipId), ct);
            case "evaluation":
                return await CanReadEvaluationFileAsync(url, uid, ct);
            case "certificate":
                return await CanReadCertificateFileAsync(url, uid, ct);
            case "cv":
                return await db.Applications.AnyAsync(x => x.StudentId == uploaderId && x.CvUrl == url
                    && x.Student.CvShareConsent && x.Status != ApplicationStatus.Withdrawn
                    && x.Status != ApplicationStatus.Rejected && x.Status != ApplicationStatus.Expired
                    && x.JobPost.Company.VerifyStatus == CompanyVerifyStatus.Verified
                    && x.JobPost.Company.Members.Any(m => m.UserId == uid && m.MemberRole != CompanyMemberRole.Mentor), ct);
            case "company":
                return await db.CompanyMembers.AnyAsync(m => m.UserId == uid && m.Company.ProofDocumentUrl == url, ct);
            case "form":
                return await db.FormTemplates.AsNoTracking().AnyAsync(x => x.FileUrl == url, ct);
            case "kb":
                var role = me.Role?.ToString();
                if (role is null) return false;
                var visibility = await db.KbDocuments.AsNoTracking()
                    .Where(x => x.FileUrl == url && x.IsActive)
                    .Select(x => x.VisibilityRoles)
                    .ToListAsync(ct);
                return visibility.Any(roles => KbVisibility.Split(roles).Contains(role, StringComparer.OrdinalIgnoreCase));
            default:
                return false;
        }
    }

    private async Task<bool> CanReadEvaluationFileAsync(string url, Guid uid, CancellationToken ct)
    {
        var evaluations = await db.Evaluations.AsNoTracking()
            .Where(x => x.SignedFileUrl == url)
            .Select(x => new { x.InternshipId, x.EvaluatorId, x.EvaluatorRole, x.IsDraft })
            .ToListAsync(ct);
        if (evaluations.Count != 1) return false;
        var evaluation = evaluations[0];

        InternshipAccessInfo access;
        try { access = await internships.AuthorizeReadAsync(evaluation.InternshipId, ct); }
        catch (ForbiddenException) { return false; }

        return me.Role switch
        {
            Role.Student => access.IsScorePublished && !evaluation.IsDraft,
            Role.CompanyMember => evaluation.EvaluatorRole == EvaluatorRole.Company,
            Role.Lecturer => evaluation.EvaluatorId == uid || access.LecturerId == uid,
            _ => false
        };
    }

    private async Task<bool> CanReadCertificateFileAsync(string url, Guid uid, CancellationToken ct)
    {
        var records = await db.BlockchainRecords.AsNoTracking()
            .Where(x => x.FileUrl == url)
            .Select(x => x.InternshipId)
            .ToListAsync(ct);
        foreach (var id in records)
        {
            InternshipAccessInfo access;
            try { access = await internships.AuthorizeReadAsync(id, ct); }
            catch (ForbiddenException) { continue; }
            if (me.Role != Role.Lecturer || access.LecturerId == uid) return true;
        }
        return false;
    }

    private async Task<bool> HasInternshipAccessAsync(IQueryable<Guid> internshipIds, CancellationToken ct)
    {
        foreach (var id in await internshipIds.Distinct().ToListAsync(ct))
        {
            try
            {
                await internships.AuthorizeReadAsync(id, ct);
                return true;
            }
            catch (ForbiddenException) { }
        }
        return false;
    }

    public async Task<Attachment> GetAsync(Guid id, string? category, CancellationToken ct)
    {
        var a = Guard.Found(await db.Attachments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct), "Tệp đính kèm");
        if (category is not null && !a.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
            throw new BadRequestException("Tệp đính kèm không đúng loại");
        return a;
    }

    private sealed class BoundedReadStream(Stream inner, long maxBytes) : Stream
    {
        private long _total;
        public override bool CanRead => inner.CanRead;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => _total; set => throw new NotSupportedException(); }
        public override void Flush() => throw new NotSupportedException();
        public override int Read(byte[] buffer, int offset, int count) => Count(inner.Read(buffer, offset, count));
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            Count(await inner.ReadAsync(buffer, cancellationToken));
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        private int Count(int read)
        {
            _total += read;
            if (_total > maxBytes)
                throw new BadRequestException($"Dung lượng tối đa {maxBytes >> 20} MB");
            return read;
        }
    }
}
