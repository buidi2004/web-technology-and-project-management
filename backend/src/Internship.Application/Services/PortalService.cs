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

public sealed class PortalService(IAppDbContext db, ICurrentUserService me, Notifier notifier)
{
    public async Task<PublicPortalDto> GetPublicAsync(CancellationToken ct)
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
            ImageUrl = string.IsNullOrWhiteSpace(r.ImageUrl) ? null : r.ImageUrl.Trim(),
            PublishedAt = r.PublishedAt ?? DateTime.UtcNow,
            IsPublished = r.IsPublished,
            IsFeatured = r.IsFeatured,
            AuthorName = string.IsNullOrWhiteSpace(r.AuthorName) ? "Giáo vụ Khoa" : r.AuthorName.Trim(),
            UpdatedByUserId = me.UserId
        };
        db.PortalNews.Add(entity);
        notifier.Audit("CreatePortalNews", "PortalNews", entity.Id, newValues: new { entity.Title, entity.Category, entity.IsPublished });
        await db.SaveChangesAsync(ct);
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
        entity.ImageUrl = string.IsNullOrWhiteSpace(r.ImageUrl) ? null : r.ImageUrl.Trim();
        if (r.PublishedAt.HasValue) entity.PublishedAt = r.PublishedAt.Value;
        entity.IsPublished = r.IsPublished;
        entity.IsFeatured = r.IsFeatured;
        if (!string.IsNullOrWhiteSpace(r.AuthorName)) entity.AuthorName = r.AuthorName.Trim();
        entity.UpdatedByUserId = me.UserId;
        notifier.Audit("UpdatePortalNews", "PortalNews", entity.Id, oldValues, new { entity.Title, entity.Category, entity.IsPublished });
        await db.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    public async Task DeleteNewsAsync(Guid id, CancellationToken ct)
    {
        var entity = await db.PortalNews.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("Không tìm thấy bài viết");
        notifier.Audit("DeletePortalNews", "PortalNews", entity.Id, oldValues: new { entity.Title, entity.Category });
        db.PortalNews.Remove(entity);
        await db.SaveChangesAsync(ct);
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
            ImageUrl = r.ImageUrl.Trim(),
            TakenAt = string.IsNullOrWhiteSpace(r.TakenAt) ? null : r.TakenAt.Trim(),
            IsPublished = r.IsPublished,
            SortOrder = r.SortOrder
        };
        db.GalleryPhotos.Add(entity);
        notifier.Audit("CreateGalleryPhoto", "GalleryPhoto", entity.Id, newValues: new { entity.Title, entity.Category, entity.IsPublished });
        await db.SaveChangesAsync(ct);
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
        entity.ImageUrl = r.ImageUrl.Trim();
        entity.TakenAt = string.IsNullOrWhiteSpace(r.TakenAt) ? null : r.TakenAt.Trim();
        entity.IsPublished = r.IsPublished;
        entity.SortOrder = r.SortOrder;
        notifier.Audit("UpdateGalleryPhoto", "GalleryPhoto", entity.Id, oldValues, new { entity.Title, entity.Category, entity.IsPublished });
        await db.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    public async Task DeletePhotoAsync(Guid id, CancellationToken ct)
    {
        var entity = await db.GalleryPhotos.FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("Không tìm thấy hình ảnh");
        notifier.Audit("DeleteGalleryPhoto", "GalleryPhoto", entity.Id, oldValues: new { entity.Title, entity.ImageUrl });
        db.GalleryPhotos.Remove(entity);
        await db.SaveChangesAsync(ct);
    }

    private static PortalNewsDto ToDto(PortalNews n) =>
        new(n.Id, n.Title, n.Category, n.Summary, n.Content, n.ImageUrl, n.PublishedAt, n.IsPublished, n.IsFeatured, n.AuthorName);

    private static GalleryPhotoDto ToDto(GalleryPhoto g) =>
        new(g.Id, g.Title, g.Category, g.Caption, g.ImageUrl, g.TakenAt, g.IsPublished, g.SortOrder);
}
