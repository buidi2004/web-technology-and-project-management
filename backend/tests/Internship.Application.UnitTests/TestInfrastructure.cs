using Internship.Application.Abstractions;
using Internship.Application.Common.Options;
using Internship.Application.Services;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using InternshipEntity = Internship.Domain.Entities.Internship;

namespace Internship.Application.UnitTests;

/// <summary>Hạ tầng test dùng chung: DbContext InMemory, người dùng giả, blockchain giả, kho file giả.</summary>
internal static class TestDb
{
    public static AppDbContext Create() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase("tv1-" + Guid.NewGuid()).Options);

    public static InternshipService CreateInternshipService(AppDbContext db, FakeCurrentUser me)
    {
        var notifier = new Notifier(db, me);
        var clock = new FakeTimeProvider();
        return new InternshipService(db, me, notifier, new PeriodService(db, notifier, clock, me), clock);
    }

    public static IOptions<RagOptions> Rag(Action<RagOptions>? configure = null)
    {
        var o = new RagOptions();
        configure?.Invoke(o);
        return Options.Create(o);
    }

    public static (User User, StudentProfile Student) AddStudent(AppDbContext db, string code, int credits = 118, bool passedTtcs = true)
    {
        var u = new User { Email = $"{code}@student.dthu.edu.vn", Username = code, FullName = "SV " + code, Role = Role.Student };
        var s = new StudentProfile { UserId = u.Id, User = u, StudentCode = code, Credits = credits, HasPassedTtcs = passedTtcs, ClassName = "CNTT", Major = "CNTT" };
        db.Users.Add(u);
        db.Students.Add(s);
        return (u, s);
    }

    public static InternshipPeriod AddPeriod(AppDbContext db, InternshipType type = InternshipType.Tttn, PeriodStatus status = PeriodStatus.Open)
    {
        var now = DateTime.UtcNow;
        var p = new InternshipPeriod
        {
            Name = type == InternshipType.Ttcs ? "TTCS HK1" : "TTTN HK1", Type = type, Status = status,
            RegisterStart = now.AddDays(-5), RegisterEnd = now.AddDays(10), StartDate = now.AddDays(-30), EndDate = now.AddDays(40),
            ReportDeadline = now.AddDays(45), GradingDeadline = now.AddDays(55)
        };
        db.Periods.Add(p);
        return p;
    }

    public static InternshipEntity AddInternship(AppDbContext db, InternshipPeriod period, StudentProfile student, InternshipStatus status,
        bool published = false, bool locked = false, decimal? score = null)
    {
        var i = new InternshipEntity
        {
            PeriodId = period.Id, Period = period, StudentId = student.UserId, Student = student, Status = status,
            CompanyName = "FPT Software", PositionTitle = "Backend Intern", StartDate = period.StartDate, EndDate = period.EndDate,
            IsScorePublished = published, IsScoreLocked = locked, FinalScore = score
        };
        db.Internships.Add(i);
        return i;
    }

    public static (User User, LecturerProfile Lecturer) AddLecturer(AppDbContext db, string code,
        string specialization = "CNTT", int maxStudents = 12)
    {
        var u = new User { Email = $"{code}@dthu.edu.vn", Username = code, FullName = "GV " + code, Role = Role.Lecturer };
        var l = new LecturerProfile
        {
            UserId = u.Id, User = u, LecturerCode = code, Department = "Khoa CN&KT",
            Specialization = specialization, MaxStudents = maxStudents
        };
        db.Users.Add(u);
        db.Lecturers.Add(l);
        return (u, l);
    }

    public static (Company Company, User MemberUser, CompanyMember Member) AddCompany(AppDbContext db,
        string name = "FPT Software", string taxCode = "0101234567", CompanyVerifyStatus status = CompanyVerifyStatus.Verified,
        CompanyMemberRole memberRole = CompanyMemberRole.Mentor)
    {
        var c = new Company
        {
            Name = name, TaxCode = taxCode, Address = "Cao Lãnh, Đồng Tháp",
            RepresentativeName = "Mentor " + name, ContactEmail = $"hr-{Guid.NewGuid():N}@company.vn",
            ContactPhone = "02773888999", VerifyStatus = status
        };
        var u = new User { Email = $"member-{Guid.NewGuid():N}@company.vn", Username = $"m_{Guid.NewGuid():N}"[..16], FullName = "Mentor " + name, Role = Role.CompanyMember };
        var m = new CompanyMember { UserId = u.Id, User = u, CompanyId = c.Id, Company = c, MemberRole = memberRole, Position = "Tech Lead" };
        db.Companies.Add(c);
        db.Users.Add(u);
        db.CompanyMembers.Add(m);
        return (c, u, m);
    }

    public static JobPost AddJobPost(AppDbContext db, InternshipPeriod period, Company company,
        int quota = 1, int acceptedCount = 0, JobPostStatus status = JobPostStatus.Open, DateTime? deadline = null)
    {
        var p = new JobPost
        {
            CompanyId = company.Id, Company = company, PeriodId = period.Id, Period = period,
            Title = "Backend Intern", InternshipType = period.Type, Major = "CNTT",
            Description = "Thực tập phát triển web", Requirements = "C#, React", Location = company.Address,
            Quota = quota, AcceptedCount = acceptedCount, Status = status,
            Deadline = deadline ?? period.RegisterEnd
        };
        db.JobPosts.Add(p);
        return p;
    }

    public static Domain.Entities.Application AddOfferApplication(AppDbContext db, JobPost post, StudentProfile student)
    {
        var app = new Domain.Entities.Application
        {
            JobPostId = post.Id, JobPost = post, StudentId = student.UserId, Student = student,
            CvUrl = "/api/files/cv", Status = ApplicationStatus.Accepted,
            OfferedAt = DateTime.UtcNow.AddDays(-1), RespondedAt = DateTime.UtcNow
        };
        db.Applications.Add(app);
        return app;
    }
}

internal sealed class FakeTimeProvider(DateTimeOffset? initialUtc = null) : TimeProvider
{
    private DateTimeOffset _utcNow = initialUtc ?? DateTimeOffset.UtcNow;
    public void SetUtcNow(DateTimeOffset value) => _utcNow = value.ToUniversalTime();
    public void Advance(TimeSpan delta) => _utcNow = _utcNow.Add(delta);
    public override DateTimeOffset GetUtcNow() => _utcNow;
}

internal sealed class FakeCurrentUser(Guid? userId = null, Role? role = null) : ICurrentUserService
{
    public Guid? UserId { get; set; } = userId;
    public string? Email => UserId is null ? null : "user@test";
    public Role? Role { get; set; } = role;
    public bool IsAuthenticated => UserId is not null;
    public Guid GetRequiredUserId() => UserId ?? throw new Domain.Exceptions.UnauthorizedException("Chưa đăng nhập");
}

/// <summary>Sổ cái in-memory mô phỏng InternshipRegistry; có thể ép lỗi gửi giao dịch.</summary>
internal sealed class FakeChain : IBlockchainGateway
{
    public readonly Dictionary<string, (string Hash, bool Revoked, string? ReplacedBy)> Records = new();
    public bool FailNextIssue { get; set; }
    public bool FailNextRevoke { get; set; }
    public int IssueCalls { get; private set; }

    public string ContractAddress => "0x000000000000000000000000000000000000c0de";
    public int ChainId => 80002;
    public string IssuerAddress => "";

    public Task SetIssuerAsync(string walletAddress, bool active, CancellationToken ct = default) => Task.CompletedTask;

    public Task<string> IssueAsync(string recordIdHex, string dataHashHex, CancellationToken ct = default)
    {
        IssueCalls++;
        if (FailNextIssue)
        {
            FailNextIssue = false;
            throw new HttpRequestException("RPC timeout (gas)");
        }
        if (Records.ContainsKey(recordIdHex)) throw new InvalidOperationException("record exists");
        Records[recordIdHex] = (dataHashHex, false, null);
        return Task.FromResult("0x" + new string('a', 64));
    }

    public Task<string> RevokeAsync(string recordIdHex, string? replacedByRecordIdHex, CancellationToken ct = default)
    {
        if (FailNextRevoke)
        {
            FailNextRevoke = false;
            throw new HttpRequestException("RPC timeout on revoke");
        }
        var r = Records[recordIdHex];
        Records[recordIdHex] = (r.Hash, true, replacedByRecordIdHex);
        return Task.FromResult("0x" + new string('b', 64));
    }

    public Task<ChainRecord> GetAsync(string recordIdHex, CancellationToken ct = default) =>
        Task.FromResult(Records.TryGetValue(recordIdHex, out var r)
            ? new ChainRecord(true, r.Hash, r.Revoked, DateTime.UtcNow, r.Revoked ? DateTime.UtcNow : null)
            : new ChainRecord(false, "", false, null, null));
}

internal sealed class MemoryStorage : IFileStorage
{
    public readonly Dictionary<string, byte[]> Files = new();

    public async Task<StoredFile> SaveAsync(Stream content, string fileName, string category, CancellationToken ct = default)
    {
        using var ms = new MemoryStream();
        await content.CopyToAsync(ms, ct);
        var bytes = ms.ToArray();
        var path = $"{category}/{Guid.NewGuid():N}-{fileName}";
        Files[path] = bytes;
        var sha = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant();
        return new StoredFile(path, "/files/" + path, bytes.Length, sha);
    }

    public Stream Open(string storedPath) => new MemoryStream(Files[storedPath]);
}
