using System.Text.Json;
using System.Text.Json.Serialization;
using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.Services;

public sealed record PortalNewsDto(
    Guid Id,
    string Title,
    string Category,
    string Summary,
    string Content,
    string? ImageUrl,
    DateTime PublishedAt,
    bool IsPublished,
    bool IsFeatured,
    string AuthorName);

public sealed record PortalNewsRequest(
    string Title,
    string Category,
    string Summary,
    string Content,
    string? ImageUrl,
    DateTime? PublishedAt,
    bool IsPublished,
    bool IsFeatured,
    string? AuthorName);

public sealed record GalleryPhotoDto(
    Guid Id,
    string Title,
    string Category,
    string Caption,
    string ImageUrl,
    string? TakenAt,
    bool IsPublished,
    int SortOrder);

public sealed record GalleryPhotoRequest(
    string Title,
    string Category,
    string Caption,
    string ImageUrl,
    string? TakenAt,
    bool IsPublished,
    int SortOrder);

public sealed record PublicLecturerDto(
    Guid Id,
    string Code,
    string FullName,
    string Email,
    string Department,
    string? Specialization,
    string? AvatarUrl,
    int MaxStudents);

public sealed record PublicCompanyDto(
    Guid Id,
    string TaxCode,
    string Name,
    string Industry,
    string Address,
    string? Website,
    string? Description,
    string? LogoUrl,
    string RepresentativeName,
    string ContactEmail,
    string? ContactPhone);

public sealed record PublicPortalStatsDto(
    int VerifiedCompanies,
    int OpenJobs,
    int ActiveInternships,
    int CompletedInternships,
    int OnTrackRatePercent,
    int KbDocumentCount);

public sealed record PublicPortalDto(
    IReadOnlyList<PortalNewsDto> News,
    IReadOnlyList<GalleryPhotoDto> Gallery,
    IReadOnlyList<PublicLecturerDto> Lecturers,
    IReadOnlyList<PublicCompanyDto> Companies,
    PublicPortalStatsDto Stats);

public sealed class PublicPortalCache(TimeProvider? clock = null)
{
    private static readonly TimeSpan Ttl = TimeSpan.FromSeconds(30);
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private PublicPortalDto? _value;
    private byte[]? _jsonBytes;
    private DateTimeOffset _expiresAt;
    private long _version;

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var opts = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        opts.Converters.Add(new JsonStringEnumConverter());
        return opts;
    }

    public async Task<PublicPortalDto> GetOrLoadAsync(Func<CancellationToken, Task<PublicPortalDto>> loader, CancellationToken ct)
    {
        var now = _clock.GetUtcNow();
        var cached = Volatile.Read(ref _value);
        if (cached is not null && now < _expiresAt)
            return cached;

        await _gate.WaitAsync(ct);
        try
        {
            now = _clock.GetUtcNow();
            if (_value is not null && now < _expiresAt)
                return _value;

            var startVersion = Volatile.Read(ref _version);
            var fresh = await loader(ct);
            if (Volatile.Read(ref _version) == startVersion)
            {
                _jsonBytes = JsonSerializer.SerializeToUtf8Bytes(fresh, JsonOptions);
                _value = fresh;
                _expiresAt = _clock.GetUtcNow().Add(Ttl);
            }
            return fresh;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<byte[]> GetOrLoadJsonAsync(Func<CancellationToken, Task<PublicPortalDto>> loader, CancellationToken ct)
    {
        var now = _clock.GetUtcNow();
        var cachedJson = Volatile.Read(ref _jsonBytes);
        if (cachedJson is not null && now < _expiresAt)
            return cachedJson;

        await _gate.WaitAsync(ct);
        try
        {
            now = _clock.GetUtcNow();
            if (_jsonBytes is not null && now < _expiresAt)
                return _jsonBytes;

            var startVersion = Volatile.Read(ref _version);
            var fresh = await loader(ct);
            var bytes = JsonSerializer.SerializeToUtf8Bytes(fresh, JsonOptions);
            if (Volatile.Read(ref _version) == startVersion)
            {
                _value = fresh;
                _jsonBytes = bytes;
                _expiresAt = _clock.GetUtcNow().Add(Ttl);
            }
            return bytes;
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Invalidate()
    {
        Interlocked.Increment(ref _version);
        Volatile.Write(ref _value, null);
        Volatile.Write(ref _jsonBytes, null);
        _expiresAt = DateTimeOffset.MinValue;
    }
}

public sealed class PortalService(IAppDbContext db, ICurrentUserService me, Notifier notifier, PublicPortalCache? cache = null)
{
    public Task<PublicPortalDto> GetPublicAsync(CancellationToken ct) =>
        cache is null ? LoadPublicAsync(ct) : cache.GetOrLoadAsync(LoadPublicAsync, ct);

    public async Task<byte[]> GetPublicJsonAsync(CancellationToken ct)
    {
        if (cache is not null)
            return await cache.GetOrLoadJsonAsync(LoadPublicAsync, ct);
        var dto = await LoadPublicAsync(ct);
        var opts = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        opts.Converters.Add(new JsonStringEnumConverter());
        return JsonSerializer.SerializeToUtf8Bytes(dto, opts);
    }

    private async Task<PublicPortalDto> LoadPublicAsync(CancellationToken ct)
    {
        var news = await db.PortalNews.AsNoTracking()
            .Where(n => n.IsPublished)
            .OrderByDescending(n => n.IsFeatured)
            .ThenByDescending(n => n.PublishedAt)
            .Select(n => new PortalNewsDto(n.Id, n.Title, n.Category, n.Summary, n.Content, n.ImageUrl, n.PublishedAt, n.IsPublished, n.IsFeatured, n.AuthorName))
            .ToListAsync(ct);

        var gallery = await db.GalleryPhotos.AsNoTracking()
            .Where(g => g.IsPublished)
            .OrderBy(g => g.SortOrder)
            .ThenByDescending(g => g.CreatedAt)
            .Select(g => new GalleryPhotoDto(g.Id, g.Title, g.Category, g.Caption, g.ImageUrl, g.TakenAt, g.IsPublished, g.SortOrder))
            .ToListAsync(ct);

        var lecturers = await db.Lecturers.AsNoTracking()
            .OrderBy(l => l.LecturerCode)
            .Select(l => new PublicLecturerDto(l.UserId, l.LecturerCode, l.User.FullName, l.User.Email, l.Department, l.Specialization, l.AvatarUrl, l.MaxStudents))
            .ToListAsync(ct);

        var companies = await db.Companies.AsNoTracking()
            .Where(c => c.VerifyStatus == CompanyVerifyStatus.Verified)
            .OrderBy(c => c.Name)
            .Select(c => new PublicCompanyDto(
                c.Id,
                c.TaxCode,
                c.Name,
                c.Industry ?? string.Empty,
                c.Address,
                c.Website,
                c.Description,
                c.LogoUrl,
                c.RepresentativeName,
                c.ContactEmail,
                c.ContactPhone))
            .ToListAsync(ct);

        var openJobs = await db.JobPosts.AsNoTracking()
            .CountAsync(j => j.Status == JobPostStatus.Open || j.Status == JobPostStatus.QuotaReached, ct);
        var activeInternships = await db.Internships.AsNoTracking()
            .CountAsync(i => i.Status == InternshipStatus.Active || i.Status == InternshipStatus.Approved || i.Status == InternshipStatus.Grading, ct);
        var completedInternships = await db.Internships.AsNoTracking()
            .CountAsync(i => i.Status == InternshipStatus.Passed, ct);
        var totalLogs = await db.WeeklyLogs.AsNoTracking().CountAsync(ct);
        var onTimeLogs = await db.WeeklyLogs.AsNoTracking().CountAsync(w => !w.IsLate, ct);
        var onTrackRate = totalLogs > 0 ? (int)Math.Round(onTimeLogs * 100.0 / totalLogs) : 100;
        var kbCount = await db.KbDocuments.AsNoTracking().CountAsync(d => d.IsActive, ct);

        var stats = new PublicPortalStatsDto(companies.Count, openJobs, activeInternships, completedInternships, onTrackRate, kbCount);
        return new PublicPortalDto(news, gallery, lecturers, companies, stats);
    }

    public async Task<IReadOnlyList<PortalNewsDto>> ListNewsAsync(CancellationToken ct) =>
        await db.PortalNews.AsNoTracking()
            .OrderByDescending(n => n.PublishedAt)
            .Select(n => new PortalNewsDto(n.Id, n.Title, n.Category, n.Summary, n.Content, n.ImageUrl, n.PublishedAt, n.IsPublished, n.IsFeatured, n.AuthorName))
            .ToListAsync(ct);

    public async Task<PortalNewsDto> CreateNewsAsync(PortalNewsRequest r, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(r.Title)) throw new BadRequestException("Tiêu đề tin tức không được trống");
        var summary = (r.Summary ?? string.Empty).Trim();
        var entity = new PortalNews
        {
            Title = r.Title.Trim(),
            Category = string.IsNullOrWhiteSpace(r.Category) ? "Tin tức" : r.Category.Trim(),
            Summary = summary,
            Content = string.IsNullOrWhiteSpace(r.Content) ? summary : r.Content.Trim(),
            ImageUrl = NormalizeImageUrl(r.ImageUrl, required: false),
            PublishedAt = r.PublishedAt ?? DateTime.UtcNow,
            IsPublished = r.IsPublished,
            IsFeatured = r.IsFeatured,
            AuthorName = string.IsNullOrWhiteSpace(r.AuthorName) ? "Giáo vụ Khoa" : r.AuthorName.Trim(),
            UpdatedByUserId = me.UserId
        };
        db.PortalNews.Add(entity);
        notifier.Audit("CreatePortalNews", "PortalNews", entity.Id, newValues: new { entity.Title, entity.Category, entity.IsPublished });
        await db.SaveChangesAsync(ct);
        cache?.Invalidate();
        return ToDto(entity);
    }

    public async Task<PortalNewsDto> UpdateNewsAsync(Guid id, PortalNewsRequest r, CancellationToken ct)
    {
        var entity = await db.PortalNews.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("Không tìm thấy bài viết");
        if (string.IsNullOrWhiteSpace(r.Title)) throw new BadRequestException("Tiêu đề tin tức không được trống");
        var oldValues = new { entity.Title, entity.Category, entity.IsPublished };
        entity.Title = r.Title.Trim();
        entity.Category = string.IsNullOrWhiteSpace(r.Category) ? "Tin tức" : r.Category.Trim();
        entity.Summary = (r.Summary ?? string.Empty).Trim();
        entity.Content = string.IsNullOrWhiteSpace(r.Content) ? entity.Summary : r.Content.Trim();
        entity.ImageUrl = NormalizeImageUrl(r.ImageUrl, required: false);
        if (r.PublishedAt.HasValue) entity.PublishedAt = r.PublishedAt.Value;
        entity.IsPublished = r.IsPublished;
        entity.IsFeatured = r.IsFeatured;
        if (!string.IsNullOrWhiteSpace(r.AuthorName)) entity.AuthorName = r.AuthorName.Trim();
        entity.UpdatedByUserId = me.UserId;
        notifier.Audit("UpdatePortalNews", "PortalNews", entity.Id, oldValues, new { entity.Title, entity.Category, entity.IsPublished });
        await db.SaveChangesAsync(ct);
        cache?.Invalidate();
        return ToDto(entity);
    }

    public async Task DeleteNewsAsync(Guid id, CancellationToken ct)
    {
        var entity = await db.PortalNews.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("Không tìm thấy bài viết");
        notifier.Audit("DeletePortalNews", "PortalNews", entity.Id, oldValues: new { entity.Title, entity.Category });
        db.PortalNews.Remove(entity);
        await db.SaveChangesAsync(ct);
        cache?.Invalidate();
    }

    public async Task<IReadOnlyList<GalleryPhotoDto>> ListGalleryAsync(CancellationToken ct) =>
        await db.GalleryPhotos.AsNoTracking()
            .OrderBy(g => g.SortOrder)
            .ThenByDescending(g => g.CreatedAt)
            .Select(g => new GalleryPhotoDto(g.Id, g.Title, g.Category, g.Caption, g.ImageUrl, g.TakenAt, g.IsPublished, g.SortOrder))
            .ToListAsync(ct);

    public async Task<GalleryPhotoDto> CreatePhotoAsync(GalleryPhotoRequest r, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(r.Title) || string.IsNullOrWhiteSpace(r.ImageUrl))
            throw new BadRequestException("Tiêu đề và đường dẫn ảnh không được trống");
        var entity = new GalleryPhoto
        {
            Title = r.Title.Trim(),
            Category = string.IsNullOrWhiteSpace(r.Category) ? "Sinh viên thực tập" : r.Category.Trim(),
            Caption = (r.Caption ?? string.Empty).Trim(),
            ImageUrl = NormalizeImageUrl(r.ImageUrl, required: true)!,
            TakenAt = string.IsNullOrWhiteSpace(r.TakenAt) ? null : r.TakenAt.Trim(),
            IsPublished = r.IsPublished,
            SortOrder = r.SortOrder
        };
        db.GalleryPhotos.Add(entity);
        notifier.Audit("CreateGalleryPhoto", "GalleryPhoto", entity.Id, newValues: new { entity.Title, entity.Category, entity.IsPublished });
        await db.SaveChangesAsync(ct);
        cache?.Invalidate();
        return ToDto(entity);
    }

    public async Task<GalleryPhotoDto> UpdatePhotoAsync(Guid id, GalleryPhotoRequest r, CancellationToken ct)
    {
        var entity = await db.GalleryPhotos.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("Không tìm thấy hình ảnh");
        if (string.IsNullOrWhiteSpace(r.Title) || string.IsNullOrWhiteSpace(r.ImageUrl))
            throw new BadRequestException("Tiêu đề và đường dẫn ảnh không được trống");
        var oldValues = new { entity.Title, entity.Category, entity.IsPublished };
        entity.Title = r.Title.Trim();
        entity.Category = string.IsNullOrWhiteSpace(r.Category) ? "Sinh viên thực tập" : r.Category.Trim();
        entity.Caption = (r.Caption ?? string.Empty).Trim();
        entity.ImageUrl = NormalizeImageUrl(r.ImageUrl, required: true)!;
        entity.TakenAt = string.IsNullOrWhiteSpace(r.TakenAt) ? null : r.TakenAt.Trim();
        entity.IsPublished = r.IsPublished;
        entity.SortOrder = r.SortOrder;
        notifier.Audit("UpdateGalleryPhoto", "GalleryPhoto", entity.Id, oldValues, new { entity.Title, entity.Category, entity.IsPublished });
        await db.SaveChangesAsync(ct);
        cache?.Invalidate();
        return ToDto(entity);
    }

    public async Task DeletePhotoAsync(Guid id, CancellationToken ct)
    {
        var entity = await db.GalleryPhotos.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("Không tìm thấy hình ảnh");
        notifier.Audit("DeleteGalleryPhoto", "GalleryPhoto", entity.Id, oldValues: new { entity.Title, entity.ImageUrl });
        db.GalleryPhotos.Remove(entity);
        await db.SaveChangesAsync(ct);
        cache?.Invalidate();
    }

    private static string? NormalizeImageUrl(string? raw, bool required)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            if (required) throw new BadRequestException("Đường dẫn ảnh không được trống");
            return null;
        }
        var trimmed = raw.Trim();
        if (trimmed.Any(char.IsControl))
            throw new BadRequestException("Đường dẫn ảnh chứa ký tự không hợp lệ");
        if (trimmed.StartsWith("/images/", StringComparison.OrdinalIgnoreCase) && !trimmed.Contains("..", StringComparison.Ordinal))
            return trimmed;
        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) &&
            (uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
             uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
            return trimmed;
        throw new BadRequestException("Đường dẫn ảnh không hợp lệ (chỉ chấp nhận /images/, http:// hoặc https://)");
    }

    private static PortalNewsDto ToDto(PortalNews n) =>
        new(n.Id, n.Title, n.Category, n.Summary, n.Content, n.ImageUrl, n.PublishedAt, n.IsPublished, n.IsFeatured, n.AuthorName);

    private static GalleryPhotoDto ToDto(GalleryPhoto g) =>
        new(g.Id, g.Title, g.Category, g.Caption, g.ImageUrl, g.TakenAt, g.IsPublished, g.SortOrder);
}
