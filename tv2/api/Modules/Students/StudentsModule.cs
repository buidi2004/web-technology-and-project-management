using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Internship.Infrastructure;
using Internship.SharedContracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using FluentValidation;

namespace Internship.Modules.Students;

public static class StudentsModule
{
    public static IServiceCollection AddStudentsModule(this IServiceCollection services, StudentsOptions options)
    {
        services.AddSingleton(options); services.AddSingleton<Catalogs>(); services.AddSingleton<PrivateCvStorage>();
        services.TryAddSingleton<TimeProvider>(TimeProvider.System); services.AddScoped<StudentsService>();
        services.AddSingleton<IValidator<CvMetadataInput>, CvMetadataValidator>();
        services.AddSingleton<IValidator<StudentProfileInput>, StudentProfileValidator>();
        services.AddScoped<IStudentReadPort>(sp => sp.GetRequiredService<StudentsService>());
        services.AddScoped<ICvReadPort>(sp => sp.GetRequiredService<StudentsService>());
        services.AddScoped<CvCleanupService>();
        services.AddHostedService<CvCleanupWorker>();
        services.ConfigureHttpJsonOptions(o =>
        {
            o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
            o.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
        });
        services.AddAuthorizationBuilder().AddPolicy("StudentsOnly", p => p.RequireAuthenticatedUser().RequireRole("STUDENT"));
        services.AddRateLimiter(o =>
        {
            o.AddPolicy("students-upload", context => RateLimitPartition.GetFixedWindowLimiter(
                context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
            o.OnRejected = async (context, ct) =>
            { context.HttpContext.Response.StatusCode = 429; await context.HttpContext.Response.WriteAsJsonAsync(new ErrorDto("RATE_LIMITED", "Bạn thao tác quá nhanh. Vui lòng thử lại sau một phút.", null, context.HttpContext.TraceIdentifier), ct); };
        });
        return services;
    }
    private static Guid Actor(HttpContext ctx) => Guid.TryParse(ctx.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? ctx.User.FindFirstValue("sub"), out var id)
        ? id : throw new ModuleError(401, "UNAUTHENTICATED", "Vui lòng đăng nhập.");
    public static IEndpointRouteBuilder MapStudentsModule(this IEndpointRouteBuilder routes)
    {
        // Catalog JSON is also consumable directly from contracts/catalogs by M3/M5.
        routes.MapGet("/api/v1/catalogs/{name}", IResult (string name, Catalogs c) => name == "cities" ? Results.Ok(c.Cities) :
            c.All.TryGetValue(name, out var items) ? Results.Ok(items) : throw ModuleError.Missing()).AllowAnonymous();
        var g = routes.MapGroup("/api/v1/students/me").RequireAuthorization("StudentsOnly");
        g.AddEndpointFilter(async (context, next) =>
        { context.HttpContext.Response.Headers.CacheControl = "no-store, private"; return await next(context); });
        g.MapGet("", async (HttpContext h, StudentsService s, CancellationToken ct) => Results.Ok(await s.GetProfileAsync(Actor(h), ct)));
        g.MapPut("", async (HttpContext h, StudentProfileInput input, StudentsService s, CancellationToken ct) =>
        { var result = await s.SaveProfileAsync(Actor(h), input, ct); return result.Created ? Results.Created("/api/v1/students/me", result.Profile) : Results.Ok(result.Profile); });
        g.MapGet("/cvs", async (HttpContext h, StudentsService s, CancellationToken ct) =>
        {
            var query = h.Request.Query;
            if (query.ContainsKey("includeArchived") && !bool.TryParse(query["includeArchived"], out _)) throw ModuleError.Invalid("includeArchived phải là true hoặc false.");
            int Number(string name, int fallback) => !query.ContainsKey(name) ? fallback : int.TryParse(query[name], out var value) ? value : throw ModuleError.Invalid("Phân trang không hợp lệ.");
            _ = bool.TryParse(query["includeArchived"], out var includeArchived);
            return Results.Ok(await s.ListAsync(Actor(h), includeArchived, Number("page", 1), Number("pageSize", 20), ct));
        });
        g.MapPost("/cvs", async (HttpContext h, StudentsService s, CancellationToken ct) =>
        {
            if (!h.Request.HasFormContentType) throw ModuleError.Invalid("Upload yêu cầu multipart/form-data.");
            var form = await h.Request.ReadFormAsync(ct);
            if (form.Files.Count != 1 || form.Files[0].Name != "file") throw ModuleError.Invalid("Chọn đúng một PDF ở trường file.");
            var file = form.Files[0];
            if (file.Length > PrivateCvStorage.MaxFileBytes) throw new ModuleError(413, "FILE_TOO_LARGE", "Mỗi CV tối đa 5 MiB.");
            await using var stream = file.OpenReadStream();
            var cv = await s.UploadAsync(Actor(h), stream, file.FileName, file.ContentType, ct);
            return Results.Created($"/api/v1/students/me/cvs/{cv.CvId}/file", cv);
        }).RequireRateLimiting("students-upload");
        g.MapPut("/default-cv", async (HttpContext h, DefaultCvInput input, StudentsService s, CancellationToken ct) => Results.Ok(await s.DefaultAsync(Actor(h), input, ct)));
        g.MapGet("/cvs/{id:guid}/usage", async (HttpContext h, Guid id, StudentsService s, CancellationToken ct) => Results.Ok(await s.GetUsageAsync(Actor(h), id, ct)));
        g.MapPut("/cvs/{id:guid}/metadata", async (HttpContext h, Guid id, CvMetadataInput input, StudentsService s, CancellationToken ct) =>
            Results.Ok(await s.UpdateMetadataAsync(Actor(h), id, input, ct)));
        g.MapPost("/cvs/{id:guid}/archive", async (HttpContext h, Guid id, VersionInput input, StudentsService s, CancellationToken ct) =>
        { await s.ArchiveAsync(Actor(h), id, input.ExpectedVersion, ct); return Results.NoContent(); });
        g.MapPost("/cvs/{id:guid}/restore", async (HttpContext h, Guid id, VersionInput input, StudentsService s, CancellationToken ct) =>
        { await s.RestoreAsync(Actor(h), id, input.ExpectedVersion, ct); return Results.NoContent(); });
        g.MapDelete("/cvs/{id:guid}", async (HttpContext h, Guid id, long expectedVersion, StudentsService s, CancellationToken ct) =>
        { await s.DeleteAsync(Actor(h), id, expectedVersion, ct); return Results.NoContent(); });
        g.MapGet("/cvs/{id:guid}/file", async (HttpContext h, Guid id, StudentsService s, CancellationToken ct) =>
        {
            if (await s.GetOwnedAsync(id, Actor(h), ct) is null) throw new ModuleError(404, "CV_NOT_FOUND", "Không tìm thấy CV.");
            var file = await s.OpenContentAsync(id, ct) ?? throw new ModuleError(404, "CV_NOT_FOUND", "Không tìm thấy CV.");
            h.Response.Headers.XContentTypeOptions = "nosniff"; h.Response.Headers.CacheControl = "no-store, private";
            return Results.File(file.Stream, "application/pdf", file.OriginalFilename, enableRangeProcessing: false);
        });
        return routes;
    }
    // TV1 may fold this mapping into their common exception middleware.
    public static IApplicationBuilder UseStudentsErrors(this IApplicationBuilder app) => app.Use(async (ctx, next) =>
    {
        try { await next(); }
        catch (OperationCanceledException) when (ctx.RequestAborted.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (ctx.Response.HasStarted) throw;
            var (status, code, message, details) = ex switch
            {
                ModuleError e => (e.Status, e.Code, e.Message, e.Details),
                ValidationException e => (400, "VALIDATION_ERROR", "Dữ liệu hồ sơ không hợp lệ.",
                    (object)e.Errors.GroupBy(error => JsonNamingPolicy.CamelCase.ConvertName(error.PropertyName))
                        .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).Distinct().ToArray())),
                DbUpdateConcurrencyException => (409, "VERSION_CONFLICT", "Dữ liệu đã thay đổi. Hãy tải lại.", null),
                BadHttpRequestException { StatusCode: 413 } => (413, "FILE_TOO_LARGE", "Tệp vượt quá kích thước cho phép.", null),
                BadHttpRequestException or JsonException or InvalidDataException => (400, "VALIDATION_ERROR", "Dữ liệu hoặc định dạng yêu cầu không hợp lệ.", null),
                _ when IsLockError(ex) => (503, "RETRY_LATER", "Dữ liệu đang được xử lý. Vui lòng thử lại.", null),
                _ => (500, "INTERNAL_ERROR", "Không thể xử lý yêu cầu. Vui lòng thử lại.", null)
            };
            if (status == 500) ctx.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("StudentsErrors").LogError("Unhandled students request failure: {Type}; trace {TraceId}; stack {Stack}", ex.GetType().Name, ctx.TraceIdentifier, ex.StackTrace);
            ctx.Response.StatusCode = status;
            await ctx.Response.WriteAsJsonAsync(new ErrorDto(code, message, details, ctx.TraceIdentifier));
        }
    });
    private static bool IsLockError(Exception e) => e.GetType().GetProperty("Number")?.GetValue(e) is 1205 or 1222 or -2 || (e.InnerException != null && IsLockError(e.InnerException));
}

internal sealed class CvCleanupWorker(IServiceScopeFactory scopeFactory, ILogger<CvCleanupWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        do
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                await scope.ServiceProvider.GetRequiredService<CvCleanupService>().SweepAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception e) { logger.LogWarning("CV cleanup deferred; retry in 30s ({Type}).", e.GetType().Name); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}

public sealed class CvCleanupService(IStudentsDbContext db, PrivateCvStorage storage, TimeProvider clock, ILogger<CvCleanupService> logger)
{
    public async Task SweepAsync(CancellationToken ct)
    {
        var cutoff = clock.GetUtcNow().UtcDateTime.AddHours(-24); storage.CleanStaging(cutoff);
        foreach (var key in storage.PendingKeys().Concat(storage.OldOrphanKeys(cutoff)).Distinct().ToArray())
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                if (!await db.StudentCvs.AsNoTracking().AnyAsync(x => x.FileKey == key, ct)) storage.DeleteQueued(key);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            { logger.LogWarning("One CV cleanup deferred; durable job retained ({Type}).", e.GetType().Name); }
        }
    }
}
