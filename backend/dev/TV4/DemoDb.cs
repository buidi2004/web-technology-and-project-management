using Internship.Applications;
using Microsoft.EntityFrameworkCore;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace TV4;

public class Account
{
    public Guid Id { get; init; }
    public string Role { get; init; } = "STUDENT";
    public string Status { get; set; } = "ACTIVE";
    public int TokenVersion { get; set; } = 1;
    public string? TermCode { get; init; }
}
public class Profile
{
    public Guid UserId { get; init; }
    public required string FullName { get; init; }
    public bool Complete { get; set; } = true;
}
public class Cv
{
    public Guid Id { get; init; }
    public Guid StudentUserId { get; init; }
    public required string Filename { get; init; }
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    public DateTime? ArchivedAt { get; set; }
}
public class Employer
{
    public Guid Id { get; init; }
    public Guid OwnerUserId { get; init; }
    public string VerificationStatus { get; set; } = "VERIFIED";
    public required string Name { get; init; }
}
public class Post
{
    public Guid Id { get; init; }
    public Guid EmployerId { get; init; }
    public required string Title { get; init; }
    public string Status { get; set; } = "APPROVED";
    public DateTime DeadlineAt { get; set; } = DateTime.UtcNow.AddMonths(3);
    public long Version { get; set; } = 1;
}

// Only the Development host includes these minimal M1–M3 fixtures.
public class DemoDb(DbContextOptions<DemoDb> options) : DbContext(options)
{
    public const string Term = "2026-HK1";
    public static Guid Key(int n) => Guid.Parse($"40000000-0000-4000-8000-{n:D12}");
    protected override void OnModelCreating(ModelBuilder m)
    {
        m.Entity<Account>().ToTable("auth_users");
        m.Entity<Profile>().ToTable("student_profiles").HasKey(x => x.UserId);
        m.Entity<Cv>().ToTable("student_cvs");
        m.Entity<Employer>().ToTable("employer_profiles");
        m.Entity<Post>().ToTable("internship_posts");
        ApplicationModel.Columns(m.Entity<Account>());
        ApplicationModel.Columns(m.Entity<Profile>());
        ApplicationModel.Columns(m.Entity<Cv>());
        ApplicationModel.Columns(m.Entity<Employer>());
        ApplicationModel.Columns(m.Entity<Post>());
        m.ConfigureApplications<Account, Profile, Post, Cv>();
    }

    public async Task ResetTestAsync()
    {
        if (Database.GetDbConnection().Database != "internship_tv4_test")
            throw new InvalidOperationException("Reset is restricted to internship_tv4_test.");
        await using var tx = await Database.BeginTransactionAsync();
        await Database.ExecuteSqlRawAsync("DELETE FROM student_confirmations");
        await Database.ExecuteSqlRawAsync("DELETE FROM application_status_history");
        await Database.ExecuteSqlRawAsync("DELETE FROM applications");
        await Database.ExecuteSqlRawAsync("UPDATE auth_users SET status='ACTIVE'");
        await Database.ExecuteSqlRawAsync("UPDATE employer_profiles SET verification_status='VERIFIED'");
        await Database.ExecuteSqlRawAsync("UPDATE internship_posts SET status='APPROVED', deadline_at=UTC_TIMESTAMP()+INTERVAL 1 DAY");
        await Database.ExecuteSqlRawAsync("UPDATE student_profiles SET complete=1");
        await Database.ExecuteSqlInterpolatedAsync($"UPDATE student_cvs SET archived_at=NULL WHERE id={Key(11)}");
        await tx.CommitAsync();
    }

    public async Task SeedAsync()
    {
        if (await Set<Account>().AnyAsync()) return;
        AddRange(new Account { Id = Key(1), TermCode = Term }, new Account { Id = Key(2), TermCode = Term },
            new Account { Id = Key(3), Role = "EMPLOYER" }, new Account { Id = Key(4), Role = "EMPLOYER" },
            new Account { Id = Key(5), Role = "SCHOOL_ADMIN" }, new Account { Id = Key(6), Role = "SYSTEM_ADMIN" },
            new Profile { UserId = Key(1), FullName = "Nguyễn Minh An" },
            new Profile { UserId = Key(2), FullName = "Trần Gia Bình" },
            new Cv { Id = Key(11), StudentUserId = Key(1), Filename = "Minh-An-Web.pdf" },
            new Cv { Id = Key(12), StudentUserId = Key(2), Filename = "Gia-Binh.pdf" },
            new Cv { Id = Key(13), StudentUserId = Key(1), Filename = "Minh-An-Data.pdf" },
            new Cv { Id = Key(14), StudentUserId = Key(1), Filename = "Archive.pdf", ArchivedAt = DateTime.UtcNow },
            new Employer { Id = Key(21), OwnerUserId = Key(3), Name = "Sen Studio" },
            new Employer { Id = Key(22), OwnerUserId = Key(4), Name = "Sông Xanh" });
        string[] names = ["Phát triển Frontend", "Kỹ sư dữ liệu", "Kiểm thử phần mềm", "Lập trình .NET"];
        for (int i = 0; i < 36; i++)
            Add(new Post { Id = Key(101 + i), EmployerId = Key(i == 3 ? 22 : 21),
                Title = names[i % 4] + (i < 4 ? "" : $" • Nhóm {i / 4 + 1}") });
        await SaveChangesAsync();
    }
}

public static class DemoPdf
{
    public static readonly byte[] Bytes = Make();
    private static byte[] Make()
    {
        using var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        var page = builder.AddPage(595, 842);
        page.AddText("TV4 | Sample CV - fictional data", 18, new(50, 740), font);
        page.AddText("Internship candidate / Web development / React, SQL, .NET", 12, new(50, 700), font);
        var bytes = builder.Build();
        using var parsed = PdfDocument.Open(bytes);
        if (parsed.NumberOfPages != 1 || parsed.GetPage(1).Text.Length == 0) throw new InvalidDataException();
        return bytes;
    }
}
