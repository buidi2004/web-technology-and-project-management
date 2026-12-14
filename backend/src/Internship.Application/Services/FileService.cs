using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using Internship.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.Services;

public sealed record AttachmentDto(Guid Id, string FileName, string Url, long SizeBytes, string Sha256, string Category);

/// <summary>Upload file theo yêu cầu phi chức năng: chỉ PDF/DOCX/JPG/PNG, CV ≤ 5MB, báo cáo ≤ 20MB.</summary>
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

    public static bool IsAllowedCategory(string c) => Rules.ContainsKey(c);

    public async Task<AttachmentDto> UploadAsync(Stream content, string fileName, long length, string category, CancellationToken ct, bool anonymousOk = false)
    {
        if (!Rules.TryGetValue(category, out var rule)) throw new BadRequestException("Loại tệp không hợp lệ");
        var ext = Path.GetExtension(fileName);
        if (!rule.Ext.Contains(ext, StringComparer.OrdinalIgnoreCase))
            throw new BadRequestException($"Chỉ chấp nhận định dạng: {string.Join(", ", rule.Ext)}");
        if (length > rule.Max) throw new BadRequestException($"Dung lượng tối đa {rule.Max >> 20} MB");
        var uid = anonymousOk ? me.UserId ?? Guid.Empty : me.GetRequiredUserId();
        var f = await storage.SaveAsync(content, fileName, category, ct);
        if (f.SizeBytes > rule.Max)
            throw new BadRequestException($"Dung lượng tối đa {rule.Max >> 20} MB");
        var a = new Attachment
        {
            UploadedByUserId = uid, Category = category, FileName = Path.GetFileName(fileName), StoredPath = f.StoredPath,
            ContentType = "application/octet-stream", SizeBytes = f.SizeBytes, Sha256Hash = f.Sha256
        };
        db.Attachments.Add(a);
        await db.SaveChangesAsync(ct);
        return new AttachmentDto(a.Id, a.FileName, $"/api/files/{a.Id}", a.SizeBytes, a.Sha256Hash, a.Category);
    }

    public async Task<(Stream Stream, string FileName)> OpenAsync(Guid id, CancellationToken ct)
    {
        var a = Guard.Found(await db.Attachments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct), "Tệp");
        return (storage.Open(a.StoredPath), a.FileName);
    }

    public async Task<Attachment> GetAsync(Guid id, string? category, CancellationToken ct)
    {
        var a = Guard.Found(await db.Attachments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct), "Tệp đính kèm");
        if (category is not null && !a.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
            throw new BadRequestException("Tệp đính kèm không đúng loại");
        return a;
    }
}
