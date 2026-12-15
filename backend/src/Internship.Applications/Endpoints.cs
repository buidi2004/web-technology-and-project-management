using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using MySql.Data.MySqlClient;
using static Internship.Applications.ApplicationStatus;
using static Internship.Applications.Fault;

namespace Internship.Applications;

public static class Endpoints
{
    public static IServiceCollection AddApplications<TContext>(this IServiceCollection services) where TContext : DbContext
    {
        services.TryAddSingleton(TimeProvider.System);
        return services.AddScoped(sp => new ApplicationStore(sp.GetRequiredService<TContext>()))
            .AddScoped<Queries>().AddScoped<ApplicationService>()
            .AddScoped<IApplicationReadPort, ApplicationReads>().AddScoped<IApplicationStatsPort, ApplicationStats>();
    }

    // Mount after routing and before authentication. The host validates JWTs and tokenVersion.
    public static void UseApplicationErrors(this IApplicationBuilder app) => app.Use(async (ctx, next) =>
    {
        if (ctx.GetEndpoint()?.Metadata.GetMetadata<ApplicationEndpoint>() == null)
        {
            await next();
            return;
        }
        ctx.Response.Headers.CacheControl = "private, no-store";
        try
        {
            await next();
            if (!ctx.Response.HasStarted && ctx.Response.StatusCode is 400 or 401 or 403)
                await Error(ctx, ctx.Response.StatusCode switch { 401 => Unauthorized(), 403 => Forbidden(), _ => Invalid() });
        }
        catch (Exception e) when (!ctx.Response.HasStarted && !ctx.RequestAborted.IsCancellationRequested)
        {
            var fault = e switch
            {
                Fault f => f,
                BadHttpRequestException => Invalid(),
                DbUpdateConcurrencyException => Conflict("VERSION_CONFLICT"),
                _ when e.GetBaseException() is MySqlException { Number: 1205 or 1213 } => new Fault(503, "RETRY_LATER"),
                _ when e.GetBaseException() is MySqlException { Number: 1062 } sql &&
                    sql.Message.Contains("uq_active_term") => Conflict("CONFIRMATION_EXISTS"),
                _ when e.GetBaseException() is MySqlException { Number: 1062 } dup &&
                    dup.Message.Contains("uq_student_post") => Conflict("APPLICATION_DUPLICATE"),
                _ => new Fault(500, "INTERNAL_ERROR")
            };
            if (fault.Status >= 500)
                ctx.RequestServices.GetRequiredService<ILogger<ApplicationService>>()
                    .LogError("M4 {Trace} {Code} {Type}", ctx.TraceIdentifier, fault.Message, e.GetBaseException().GetType().Name);
            await Error(ctx, fault);
        }
    });

    private sealed class ApplicationEndpoint;
    private static Task Error(HttpContext ctx, Fault fault)
    {
        ctx.Response.StatusCode = fault.Status;
        var message = fault.Message switch
        {
            "INVALID_STATE_TRANSITION" => "Không thể chuyển trạng thái đơn.",
            "VERSION_CONFLICT" => "Đơn đã được cập nhật. Vui lòng tải lại.",
            "APPLICATION_DUPLICATE" => "Đã nộp đơn cho tin này.",
            "CONFIRMATION_EXISTS" => "Đã xác nhận một nơi thực tập trong kỳ.",
            "CONFIRMATION_NOT_AVAILABLE" => "Lời mời chưa đủ điều kiện xác nhận.",
            "POST_NOT_AVAILABLE" => "Tin không cho phép thao tác này.",
            "CV_NOT_SELECTABLE" => "CV đã lưu trữ.",
            "STUDENT_NOT_ELIGIBLE" => "Tài khoản chưa đủ điều kiện.",
            "PROFILE_INCOMPLETE" => "Hãy hoàn thiện hồ sơ trước khi nộp đơn.",
            "UNAUTHENTICATED" => "Cần đăng nhập lại.",
            "FORBIDDEN" => "Không có quyền truy cập.",
            "CV_NOT_FOUND" or "NOT_FOUND" => "Không tìm thấy dữ liệu.",
            "RETRY_LATER" => "Vui lòng thử lại sau.",
            "VALIDATION_ERROR" => "Dữ liệu đầu vào không hợp lệ.",
            _ => "Đã xảy ra lỗi khi xử lý yêu cầu."
        };
        return ctx.Response.WriteAsJsonAsync(new ErrorDto(fault.Message, message, null, ctx.TraceIdentifier));
    }

    private static Actor User(ClaimsPrincipal user, string? required = null)
    {
        var role = user.FindFirstValue("role") ?? user.FindFirstValue(ClaimTypes.Role);
        if (!Guid.TryParse(user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
            throw Unauthorized();
        if (role is not ("EMPLOYER" or "STUDENT") || required != null && role != required) throw Forbidden();
        return new(id, role == "EMPLOYER");
    }

    public static void MapApplications(this IEndpointRouteBuilder routes)
    {
        var api = routes.MapGroup("/api/v1").WithTags("M4").WithMetadata(new ApplicationEndpoint()).RequireAuthorization();
        foreach (var code in new[] { 400, 401, 403, 404, 409, 500, 503 })
            api.WithMetadata(new Microsoft.AspNetCore.Http.ProducesResponseTypeMetadata(code, typeof(ErrorDto), ["application/json"]));
        api.MapPost("/applications", async (ApplyRequest input, ClaimsPrincipal user, ApplicationService service, CancellationToken ct) =>
        {
            var result = await service.ApplyAsync(User(user, "STUDENT"), input, ct);
            return TypedResults.Created($"/api/v1/applications/{result.ApplicationId}", result);
        });
        api.MapGet("/applications/me", (ClaimsPrincipal user, Queries q, CancellationToken ct,
            Guid? postId = null, string? status = null, int page = 1, int pageSize = 20) =>
            q.ListAsync(User(user, "STUDENT"), postId, status, page, pageSize, ct));
        api.MapGet("/employers/me/posts/{postId:guid}/applications", (Guid postId, ClaimsPrincipal user, Queries q,
            CancellationToken ct, string? status = null, int page = 1, int pageSize = 20) =>
            q.ListAsync(User(user, "EMPLOYER"), postId, status, page, pageSize, ct));
        api.MapGet("/applications/{id}", (Guid id, ClaimsPrincipal user, Queries q, CancellationToken ct) =>
            q.DetailAsync(User(user), id, ct));
        api.MapGet("/applications/{id:guid}/cv", async (Guid id, HttpContext ctx, Queries q, CancellationToken ct) =>
        {
            var file = await q.DownloadAsync(User(ctx.User), id, ct);
            ctx.Response.Headers.XContentTypeOptions = "nosniff";
            return Results.File(file.Content, "application/pdf", file.Filename);
        }).Produces(200, contentType: "application/pdf");
        api.MapPatch("/applications/{id:guid}/status", (Guid id, ClaimsPrincipal user, DecisionRequest input,
            ApplicationService service, CancellationToken ct) => service.ChangeAsync(User(user, "EMPLOYER"), id,
                ApplicationPolicy.Parse(input.Status), new(input.ExpectedVersion, input.Reason), ct));

        foreach (var (path, target) in new[] { ("withdraw", WITHDRAWN), ("confirm", CONFIRMED),
                     ("decline", DECLINED), ("cancel-confirmation", CANCELLED) })
            api.MapPost("/applications/{id:guid}/" + path, (Guid id, ClaimsPrincipal user, StudentRequest input,
                ApplicationService service, CancellationToken ct) => service.ChangeAsync(User(user, "STUDENT"), id, target, input, ct));
    }
}
