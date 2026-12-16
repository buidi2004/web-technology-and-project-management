using Internship.Infrastructure.Identity;
using Internship.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Internship.Application.UnitTests;

public class PortalSeederTests
{
    private static readonly string[] ValidNewsCategories = ["Tin tức", "Thông báo", "Sự kiện", "Hội thảo"];
    private static readonly string[] ValidGalleryCategories = ["Sinh viên thực tập", "Hoạt động khoa", "Khuôn viên DThU", "Hội thảo & Doanh nghiệp"];

    [Fact]
    public async Task DbSeeder_seeds_crawled_dthu_news_and_gallery_idempotently()
    {
        using var db = TestDb.Create();
        var seeder = new DbSeeder(db, new PasswordHasher());

        await seeder.SeedAsync();
        await seeder.SeedAsync();

        var news = await db.PortalNews.AsNoTracking().ToListAsync();
        Assert.True(news.Count >= 45, $"Expected >= 45 portal news items, got {news.Count}");
        Assert.Equal(news.Count, news.Select(n => n.Title).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        foreach (var cat in ValidNewsCategories)
        {
            var catCount = news.Count(n => n.Category == cat);
            Assert.True(catCount >= 2, $"Expected >= 2 articles in category '{cat}', got {catCount}");
        }
        Assert.True(news.Count(n => n.Category == "Thông báo") >= 8, "Expected >= 8 official Thông báo notices");
        Assert.True(
            news.Count(n => n.Content.Contains("](/images/dthu/crawl/", StringComparison.Ordinal)) >= 10,
            "Expected >= 10 articles with embedded inline crawled images");
        Assert.DoesNotContain(news, n => n.Content.Contains("Nguồn:", StringComparison.OrdinalIgnoreCase));
        Assert.All(news, n =>
        {
            Assert.Contains(n.Category, ValidNewsCategories);
            Assert.False(string.IsNullOrWhiteSpace(n.Content));
            Assert.False(string.IsNullOrWhiteSpace(n.ImageUrl));
        });

        var gallery = await db.GalleryPhotos.AsNoTracking().ToListAsync();
        Assert.True(gallery.Count >= 45, $"Expected >= 45 gallery photos, got {gallery.Count}");
        Assert.Equal(gallery.Count, gallery.Select(g => g.Title).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Equal(gallery.Count, gallery.Select(g => g.ImageUrl).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(gallery, g =>
        {
            Assert.Contains(g.Category, ValidGalleryCategories);
            Assert.StartsWith("/images/dthu/", g.ImageUrl, StringComparison.Ordinal);
        });
    }

    [Fact]
    public async Task DbSeeder_seeds_crawled_companies_and_jobs_across_all_dthu_majors_idempotently()
    {
        using var db = TestDb.Create();
        var seeder = new DbSeeder(db, new PasswordHasher());

        await seeder.SeedAsync();
        await seeder.SeedAsync();

        var companies = await db.Companies.AsNoTracking().ToListAsync();
        Assert.True(companies.Count >= 100, $"Expected >= 100 companies, got {companies.Count}");
        Assert.Equal(companies.Count, companies.Select(c => c.TaxCode).Distinct(StringComparer.OrdinalIgnoreCase).Count());

        var companyMembers = await db.CompanyMembers.AsNoTracking().Include(m => m.User).ToListAsync();
        Assert.True(companyMembers.Count >= companies.Count, $"Expected >= {companies.Count} company members, got {companyMembers.Count}");
        var coveredCompanyIds = companyMembers.Select(m => m.CompanyId).ToHashSet();
        Assert.All(companies, c => Assert.True(coveredCompanyIds.Contains(c.Id), $"Company '{c.Name}' has no recruiter account"));
        var hasher = new PasswordHasher();
        var crawledMember = companyMembers.First(m => m.User.Email.Contains("@dthu-partner.vn", StringComparison.OrdinalIgnoreCase));
        Assert.True(hasher.Verify(crawledMember.User.PasswordHash, "Hr@12345"));

        var jobs = await db.JobPosts.AsNoTracking().ToListAsync();
        Assert.True(jobs.Count >= 220, $"Expected >= 220 job posts, got {jobs.Count}");
        var distinctMajors = jobs.Select(j => j.Major).Distinct(StringComparer.Ordinal).Count();
        Assert.True(distinctMajors >= 40, $"Expected all 40 official DThU majors covered, got {distinctMajors}");
        Assert.Equal(jobs.Count, jobs.Select(j => $"{j.CompanyId:N}|{j.Title.ToLowerInvariant()}").Distinct().Count());
        Assert.DoesNotContain(jobs, j =>
            j.Description.Contains("Nguồn tuyển dụng", StringComparison.OrdinalIgnoreCase)
            || j.Description.Contains("vietnamworks", StringComparison.OrdinalIgnoreCase)
            || j.Description.Contains("topdev", StringComparison.OrdinalIgnoreCase));
        Assert.All(companies, c =>
        {
            Assert.False(string.IsNullOrWhiteSpace(c.TaxCode));
            Assert.False(string.IsNullOrWhiteSpace(c.ContactEmail));
            Assert.False(string.IsNullOrWhiteSpace(c.Address));
        });
        Assert.All(jobs, j =>
        {
            Assert.False(string.IsNullOrWhiteSpace(j.Title));
            Assert.False(string.IsNullOrWhiteSpace(j.Major));
            Assert.False(string.IsNullOrWhiteSpace(j.Description));
            Assert.False(string.IsNullOrWhiteSpace(j.Location));
        });

        Assert.True(await db.FormTemplates.CountAsync() >= 5, "Expected >= 5 form templates seeded");
        Assert.True(await db.Internships.CountAsync() >= 3, "Expected >= 3 internships seeded");
        Assert.True(await db.WeeklyLogs.CountAsync() >= 13, "Expected >= 13 weekly logs seeded");
        Assert.True(await db.Meetings.CountAsync() >= 3, "Expected >= 3 meetings seeded");
        Assert.True(await db.Evaluations.CountAsync() >= 3, "Expected >= 3 evaluations seeded");
    }
}
