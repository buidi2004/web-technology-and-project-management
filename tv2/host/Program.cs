using Internship.DevHost;
using Internship.Infrastructure;
using Internship.Modules.Students;
using Internship.SharedContracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
// Intentional hard guard: this harness contains development-only auth / M4 reference data.
if (!builder.Environment.IsDevelopment()) throw new InvalidOperationException("Students.DevHost is Development-only. Integrate api/Students.csproj into TV1's real host for Integration/Production.");
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 6 * 1024 * 1024);
builder.Services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = 6 * 1024 * 1024);
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlServer(builder.Configuration.GetConnectionString("SqlServer")
    ?? throw new InvalidOperationException("Set ConnectionStrings__SqlServer.")));
builder.Services.AddScoped<IStudentsDbContext>(sp => sp.GetRequiredService<AppDbContext>());
builder.Services.AddScoped<IUserReadPort, DevUserPort>(); builder.Services.AddScoped<IApplicationReadPort, DevApplicationPort>();
builder.Services.AddAuthentication("DevAuth").AddScheme<AuthenticationSchemeOptions, DevAuth>("DevAuth", null);
builder.Services.AddStudentsModule(new StudentsOptions(builder.Configuration["Students:StorageRoot"] ?? Path.Combine(builder.Environment.ContentRootPath, "../.local/cvs")));
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = true);
var app = builder.Build();
app.UseStudentsErrors(); app.UseAuthentication(); app.UseAuthorization(); app.UseRateLimiter();
app.Use(async (ctx, next) => { ctx.Response.Headers.CacheControl = "no-store"; await next(); });
app.MapStudentsModule();
app.MapGet("/health", () => Results.Ok(new { status = "ok", module = "M2", database = "SQL Server", developmentOnly = true }));
// Serve the reviewed contract; do not generate a second, divergent OpenAPI document.
app.MapGet("/openapi/v1.json", () => Results.File(Path.Combine(AppContext.BaseDirectory, "contracts/openapi.m2.json"), "application/json"));
app.MapScalarApiReference("/scalar", options => options.WithTitle("InternHub · TV2/M2").WithOpenApiRoutePattern("/openapi/v1.json"));
if (builder.Configuration.GetValue<bool>("Dev:Initialize"))
{
    await using var scope = app.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    // Standalone DB only. TV1 owns all production migrations; never EnsureCreated on shared DB.
    await db.Database.EnsureCreatedAsync();
    await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "contracts/20261214-profile-preferences.sql")));
    await db.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "contracts/20261215-cv-metadata.sql")));
    for (var i = 1; i <= 5; i++)
    {
        var id = Guid.Parse($"10000000-0000-0000-0000-{i:000000000000}");
        if (!await db.DevAccounts.AnyAsync(x => x.Id == id)) db.DevAccounts.Add(new() { Id = id, StudentCode = $"DEMO2026{i:000}", Role = i switch { 3 => "EMPLOYER", 4 => "SCHOOL_ADMIN", 5 => "SYSTEM_ADMIN", _ => "STUDENT" } });
    }
    await db.SaveChangesAsync();
}
app.Run();
public partial class Program;
