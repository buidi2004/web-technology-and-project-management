using System.Security.Claims;
using System.Text.Encodings.Web;
using Internship.Infrastructure;
using Internship.Modules.Students;
using Internship.SharedContracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Internship.DevHost;

// Development harness ONLY. Not M1/M4 implementations and never merged as production host.
public sealed class DevAccount
{
    public Guid Id { get; set; }
    public string Role { get; set; } = "STUDENT";
    public string Status { get; set; } = "ACTIVE";
    public string StudentCode { get; set; } = "";
}
public sealed class DevCvReference { public Guid CvId { get; set; } }
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IStudentsDbContext
{
    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();
    public DbSet<StudentSkill> StudentSkills => Set<StudentSkill>();
    public DbSet<StudentProvince> StudentProvinces => Set<StudentProvince>();
    public DbSet<StudentMode> StudentModes => Set<StudentMode>();
    public DbSet<StudentCv> StudentCvs => Set<StudentCv>();
    public DbSet<DevAccount> DevAccounts => Set<DevAccount>();
    public DbSet<DevCvReference> DevCvReferences => Set<DevCvReference>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.ConfigureStudents();
        var a = b.Entity<DevAccount>(); a.ToTable("dev_accounts"); a.HasKey(x => x.Id);
        a.Property(x => x.Id).HasColumnType("uniqueidentifier").ValueGeneratedNever(); a.Property(x => x.StudentCode).HasMaxLength(32);
        a.Property(x => x.Role).HasMaxLength(32); a.Property(x => x.Status).HasMaxLength(16);
        b.Entity<StudentProfile>().HasOne<DevAccount>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        var r = b.Entity<DevCvReference>(); r.ToTable("dev_cv_references"); r.HasKey(x => x.CvId);
        r.Property(x => x.CvId).HasColumnType("uniqueidentifier").ValueGeneratedNever();
        r.HasOne<StudentCv>().WithMany().HasForeignKey(x => x.CvId).OnDelete(DeleteBehavior.Restrict);
    }
}
public sealed class DevUserPort(AppDbContext db) : IUserReadPort
{
    public async Task<StudentIdentity?> GetStudentIdentityAsync(Guid userId, CancellationToken ct)
    { var a = await db.DevAccounts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == userId && x.Role == "STUDENT", ct); return a is null ? null : new(a.Id, a.StudentCode, "2026-HK1"); }
    public async Task<IReadOnlyList<AccountStatusRef>> LockAccountsAsync(IReadOnlyList<Guid> ids, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null) throw new InvalidOperationException("Transaction required.");
        var result = new List<AccountStatusRef>();
        foreach (var id in ids.Distinct().Order())
        { var rows = await db.DevAccounts.FromSqlInterpolated($"SELECT * FROM dev_accounts WITH (UPDLOCK, HOLDLOCK) WHERE Id = {id}").AsNoTracking().ToListAsync(ct); if (rows.SingleOrDefault() is { } a) result.Add(new(a.Id, a.Status)); }
        return result;
    }
}
public sealed class DevApplicationPort(AppDbContext db) : IApplicationReadPort
{ public Task<bool> IsCvReferencedAsync(Guid cvId, CancellationToken ct) => db.DevCvReferences.AsNoTracking().AnyAsync(x => x.CvId == cvId, ct); }
public sealed class DevAuth(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder, AppDbContext db)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Dev-User", out var raw)) return AuthenticateResult.NoResult();
        if (!Guid.TryParse(raw, out var id)) return AuthenticateResult.Fail("Invalid identity.");
        var a = await db.DevAccounts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, Context.RequestAborted);
        if (a is null || a.Status != "ACTIVE") return AuthenticateResult.Fail("Inactive identity.");
        var identity = new ClaimsIdentity([new(ClaimTypes.NameIdentifier, id.ToString()), new(ClaimTypes.Role, a.Role)], Scheme.Name);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name));
    }
    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    { Response.StatusCode = 401; return Response.WriteAsJsonAsync(new ErrorDto("UNAUTHENTICATED", "Vui lòng đăng nhập.", null, Context.TraceIdentifier)); }
    protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
    { Response.StatusCode = 403; return Response.WriteAsJsonAsync(new ErrorDto("FORBIDDEN", "Vai trò này không có quyền truy cập.", null, Context.TraceIdentifier)); }
}
