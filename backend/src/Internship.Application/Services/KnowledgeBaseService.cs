using Internship.Application.Abstractions;
using Internship.Application.Services.Rag;
using Internship.Domain.Entities;
using Internship.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.Services;

public sealed record KbDocumentDto(Guid Id, string Title, string Category, IReadOnlyList<string> VisibilityRoles, string FileName, string? FileUrl,
    string Summary, string Content, bool IsActive, int ChunkCount, string? EmbeddingModel, DateTime? IndexedAt, string UpdatedByName, DateTime UpdatedAt);
public sealed record KbDocumentRequest(string Title, string Category, List<string>? VisibilityRoles, string? Summary, string? Content, string? FileName, bool? IsActive);
public sealed record KbActiveRequest(bool IsActive);
public sealed record KbSearchHitDto(Guid DocumentId, string Title, string Category, string? Section, string Snippet, double Score);
public sealed record KbStatsDto(
    int TotalDocuments,
    int ActiveDocuments,
    int TotalChunks,
    string EmbeddingModel,
    int EmbeddingDimensions,
    VectorStoreHealth VectorStore,
    RagCacheStats Cache);

/// <summary>Quản trị kho tri thức RAG (Giáo vụ): CRUD, bật/tắt, tải tệp, đồng bộ Vector DB Qdrant, đánh chỉ mục lại, thử truy xuất & thống kê hiệu năng.</summary>
public sealed class KnowledgeBaseService(
    IAppDbContext db,
    ICurrentUserService me,
    Notifier notifier,
    KnowledgeIndexer indexer,
    KnowledgeRetriever retriever,
    IVectorStore vectorStore,
    RagQueryCache cache,
    IFileStorage storage,
    IDocumentTextExtractor extractor,
    TimeProvider clock)
{
    public static readonly string[] Categories = ["Quy chế", "Hướng dẫn", "Biểu mẫu", "FAQ"];
    private static readonly string[] AllowedExtensions = [".pdf", ".docx", ".md", ".txt"];
    private const long MaxUploadBytes = 20L << 20;
    private const int MaxContentChars = 400_000;

    public async Task<IReadOnlyList<KbDocumentDto>> ListAsync(CancellationToken ct)
    {
        var rows = await db.KbDocuments.AsNoTracking().OrderByDescending(d => d.UpdatedAt ?? d.CreatedAt).ToListAsync(ct);
        return rows.Select(ToDto).ToList();
    }

    public async Task<KbDocumentDto> GetAsync(Guid id, CancellationToken ct) =>
        ToDto(Guard.Found(await db.KbDocuments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id, ct), "Tài liệu tri thức"));

    public async Task<KbStatsDto> StatsAsync(CancellationToken ct)
    {
        var totalDocs = await db.KbDocuments.CountAsync(ct);
        var activeDocs = await db.KbDocuments.CountAsync(d => d.IsActive, ct);
        var totalChunks = await db.KbChunks.CountAsync(ct);
        var health = await vectorStore.HealthAsync(ct);
        return new KbStatsDto(totalDocs, activeDocs, totalChunks, indexer.Model, indexer.Dimensions, health, cache.Stats());
    }

    public async Task<KbDocumentDto> CreateAsync(KbDocumentRequest r, CancellationToken ct)
    {
        Validate(r, requireContent: true);
        var d = new KbDocument();
        await ApplyAsync(d, r, ct);
        db.KbDocuments.Add(d);
        var points = await indexer.IndexAsync(d, ct);
        notifier.Audit("CreateKbDocument", "KbDocument", d.Id, newValues: new { d.Title, d.VisibilityRoles });
        await db.SaveChangesAsync(ct);
        await indexer.SyncDocumentAsync(d.Id, points, ct);
        return ToDto(d);
    }

    /// <summary>Tải tệp PDF/DOCX/MD/TXT → trích văn bản → tạo tài liệu, đánh chỉ mục và đẩy vector lên Qdrant.</summary>
    public async Task<KbDocumentDto> UploadAsync(Stream content, string fileName, long length, KbDocumentRequest meta, CancellationToken ct)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext)) throw new BadRequestException($"Chỉ chấp nhận tệp: {string.Join(", ", AllowedExtensions)}");
        if (length > MaxUploadBytes) throw new BadRequestException("Dung lượng tối đa 20 MB");

        await using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        if (buffer.Length > MaxUploadBytes) throw new BadRequestException("Dung lượng tối đa 20 MB");

        buffer.Position = 0;
        string text;
        try { text = await extractor.ExtractAsync(buffer, fileName, ct); }
        catch (Exception ex) when (ex is not OperationCanceledException) { throw new BadRequestException("Không đọc được nội dung tệp: " + ex.Message); }
        if (string.IsNullOrWhiteSpace(text)) throw new BadRequestException("Tệp không có nội dung văn bản (PDF scan cần OCR trước khi tải lên)");

        buffer.Position = 0;
        var stored = await storage.SaveAsync(buffer, fileName, "kb", ct);
        var att = new Attachment
        {
            UploadedByUserId = me.GetRequiredUserId(), Category = "kb", FileName = Path.GetFileName(fileName), StoredPath = stored.StoredPath,
            ContentType = "application/octet-stream", SizeBytes = stored.SizeBytes, Sha256Hash = stored.Sha256
        };
        db.Attachments.Add(att);

        var title = string.IsNullOrWhiteSpace(meta.Title) ? Path.GetFileNameWithoutExtension(fileName) : meta.Title;
        var r = meta with { Title = title, Content = text, FileName = Path.GetFileName(fileName) };
        Validate(r, requireContent: true);
        var d = new KbDocument { FileUrl = $"/api/files/{att.Id}" };
        await ApplyAsync(d, r, ct);
        db.KbDocuments.Add(d);
        var points = await indexer.IndexAsync(d, ct);
        notifier.Audit("UploadKbDocument", "KbDocument", d.Id, newValues: new { d.Title, d.FileName, chunks = d.ChunkCount });
        await db.SaveChangesAsync(ct);
        await indexer.SyncDocumentAsync(d.Id, points, ct);
        return ToDto(d);
    }

    public async Task<KbDocumentDto> UpdateAsync(Guid id, KbDocumentRequest r, CancellationToken ct)
    {
        Validate(r, requireContent: false);
        var d = Guard.Found(await db.KbDocuments.FirstOrDefaultAsync(x => x.Id == id, ct), "Tài liệu tri thức");
        var before = (d.Title, d.Category, d.Summary, d.Content, d.VisibilityRoles, d.IsActive);
        await ApplyAsync(d, r, ct);
        IReadOnlyList<VectorPoint>? points = null;
        if (before != (d.Title, d.Category, d.Summary, d.Content, d.VisibilityRoles, d.IsActive) || d.ChunkCount == 0)
            points = await indexer.IndexAsync(d, ct);
        notifier.Audit("UpdateKbDocument", "KbDocument", d.Id, newValues: new { d.Title, d.VisibilityRoles, d.IsActive });
        await db.SaveChangesAsync(ct);
        if (points is not null) await indexer.SyncDocumentAsync(d.Id, points, ct);
        return ToDto(d);
    }

    public async Task<KbDocumentDto> SetActiveAsync(Guid id, bool isActive, CancellationToken ct)
    {
        var d = Guard.Found(await db.KbDocuments.FirstOrDefaultAsync(x => x.Id == id, ct), "Tài liệu tri thức");
        d.IsActive = isActive;
        await StampAsync(d, ct);
        notifier.Audit(isActive ? "ShowKbDocument" : "HideKbDocument", "KbDocument", d.Id);
        await db.SaveChangesAsync(ct);
        await indexer.SetActiveInVectorStoreAsync(d.Id, isActive, ct);
        return ToDto(d);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var d = Guard.Found(await db.KbDocuments.FirstOrDefaultAsync(x => x.Id == id, ct), "Tài liệu tri thức");
        db.KbChunks.RemoveRange(await db.KbChunks.Where(c => c.DocumentId == id).ToListAsync(ct));
        db.KbDocuments.Remove(d);
        notifier.Audit("DeleteKbDocument", "KbDocument", id, oldValues: new { d.Title });
        await db.SaveChangesAsync(ct);
        await indexer.DeleteFromVectorStoreAsync(id, ct);
    }

    public async Task<int> ReindexAllAsync(CancellationToken ct)
    {
        var n = await indexer.ReindexAllAsync(ct);
        notifier.Audit("ReindexKnowledgeBase", "KbDocument", "*", newValues: new { documents = n, model = indexer.Model, vectorStore = indexer.VectorProvider });
        await db.SaveChangesAsync(ct);
        return n;
    }

    /// <summary>Thử truy xuất như chatbot sẽ thấy với một vai trò cụ thể (giúp Giáo vụ kiểm tra phân quyền tài liệu).</summary>
    public async Task<IReadOnlyList<KbSearchHitDto>> SearchAsync(string q, string? role, CancellationToken ct)
    {
        Guard.Require(!string.IsNullOrWhiteSpace(q), "Nhập nội dung cần tìm");
        var r = KbVisibility.All.FirstOrDefault(x => string.Equals(x, role, StringComparison.OrdinalIgnoreCase)) ?? KbVisibility.Admin;
        var hits = await retriever.SearchAsync(q, r, ct, minScore: 0.05);
        return hits.Select(h => new KbSearchHitDto(h.DocumentId, h.Title, h.Category, h.Section,
            h.Content.Length > 280 ? h.Content[..280] + "…" : h.Content, Math.Round(h.Score, 3))).ToList();
    }

    private static void Validate(KbDocumentRequest r, bool requireContent)
    {
        Guard.Require(!string.IsNullOrWhiteSpace(r.Title) && r.Title.Trim().Length <= 300, "Tiêu đề bắt buộc, tối đa 300 ký tự");
        Guard.Require(Categories.Contains(r.Category), $"Phân loại phải là: {string.Join(", ", Categories)}");
        if (requireContent) Guard.Require(!string.IsNullOrWhiteSpace(r.Content), "Nội dung tài liệu không được để trống");
        Guard.Require((r.Content?.Length ?? 0) <= MaxContentChars, $"Nội dung tối đa {MaxContentChars:N0} ký tự");
        Guard.Require(r.VisibilityRoles is null || r.VisibilityRoles.All(v => KbVisibility.All.Contains(v, StringComparer.OrdinalIgnoreCase)),
            $"Vai trò hiển thị hợp lệ: {string.Join(", ", KbVisibility.All)}");
    }

    private async Task ApplyAsync(KbDocument d, KbDocumentRequest r, CancellationToken ct)
    {
        d.Title = r.Title.Trim();
        d.Category = r.Category;
        if (r.VisibilityRoles is not null) d.VisibilityRoles = KbVisibility.Normalize(r.VisibilityRoles);
        else if (string.IsNullOrEmpty(d.VisibilityRoles)) d.VisibilityRoles = KbVisibility.Admin;
        if (r.Summary is not null) d.Summary = r.Summary.Trim();
        if (!string.IsNullOrWhiteSpace(r.Content)) d.Content = r.Content.Trim();
        if (!string.IsNullOrWhiteSpace(r.FileName)) d.FileName = Path.GetFileName(r.FileName.Trim());
        else if (string.IsNullOrEmpty(d.FileName)) d.FileName = d.Title + ".md";
        if (r.IsActive is { } active) d.IsActive = active;
        await StampAsync(d, ct);
    }

    private async Task StampAsync(KbDocument d, CancellationToken ct)
    {
        d.UpdatedAt = clock.GetUtcNow().UtcDateTime;
        d.UpdatedByUserId = me.UserId;
        if (me.UserId is { } uid)
            d.UpdatedByName = await db.Users.Where(u => u.Id == uid).Select(u => u.FullName).FirstOrDefaultAsync(ct) ?? d.UpdatedByName;
    }

    private static KbDocumentDto ToDto(KbDocument d) => new(d.Id, d.Title, d.Category, KbVisibility.Split(d.VisibilityRoles), d.FileName, d.FileUrl,
        d.Summary, d.Content, d.IsActive, d.ChunkCount, d.EmbeddingModel, d.IndexedAt, d.UpdatedByName, d.UpdatedAt ?? d.CreatedAt);
}
