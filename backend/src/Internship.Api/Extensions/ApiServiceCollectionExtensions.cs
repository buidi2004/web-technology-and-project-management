using System.Threading.RateLimiting;
using Internship.Api.Services;
using System.IO.Compression;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using Internship.Application.Common.Options;
using Internship.Application.Abstractions;
using Internship.Domain.Enums;
using Internship.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace Internship.Api.Extensions;

public static class ApiServiceCollectionExtensions
{
    public const string CorsPolicy = "frontend";

    public static IServiceCollection AddApiServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOpenApi();
        services.AddProblemDetails();
        services.AddDataProtection();
        services.Configure<PasswordResetOptions>(configuration.GetSection("PasswordReset"));
        services.AddScoped<PasswordResetService>();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("password-reset", context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 6,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));
        });

        // Nén Brotli/Gzip cho JSON và tệp văn bản: giảm băng thông các payload danh sách lớn.
        services.AddResponseCompression(options =>
        {
            options.EnableForHttps = true;
            options.Providers.Add<BrotliCompressionProvider>();
            options.Providers.Add<GzipCompressionProvider>();
            options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(
                ["application/json", "application/problem+json", "text/plain"]);
        });
        services.Configure<BrotliCompressionProviderOptions>(options => options.Level = CompressionLevel.Fastest);

        services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        var allowedOrigins = configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>() ?? [];

        services.AddCors(options => options.AddPolicy(CorsPolicy, policy =>
        {
            if (allowedOrigins.Length > 0)
                policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().WithExposedHeaders("Content-Disposition");
            else
                policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod().WithExposedHeaders("Content-Disposition");
        }));

        var jwt = configuration
            .GetSection(JwtOptions.SectionName)
            .Get<JwtOptions>()
            ?? throw new InvalidOperationException("Thiếu cấu hình Jwt");

        if (string.IsNullOrWhiteSpace(jwt.Key) || Encoding.UTF8.GetByteCount(jwt.Key) < 32)
            throw new InvalidOperationException("Jwt:Key phải có ít nhất 32 byte");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    RoleClaimType = System.Security.Claims.ClaimTypes.Role,
                    NameClaimType = System.Security.Claims.ClaimTypes.Name
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var principal = context.Principal;
                        if (!Guid.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
                        {
                            context.Fail("Phiên đăng nhập không hợp lệ");
                            return;
                        }
                        var db = context.HttpContext.RequestServices.GetRequiredService<IAppDbContext>();
                        var account = await db.Users.AsNoTracking().Where(user => user.Id == id)
                            .Select(user => new { user.Status, user.Role, user.UpdatedAt })
                            .SingleOrDefaultAsync(context.HttpContext.RequestAborted);
                        if (account is null || account.Status != UserStatus.Active ||
                            principal!.FindFirstValue(ClaimTypes.Role) != account.Role.ToString() ||
                            principal.FindFirstValue(JwtService.SessionRevisionClaim) != JwtService.SessionRevision(account.UpdatedAt))
                            context.Fail("Phiên đăng nhập đã hết hiệu lực");
                    }
                };
            });

        services.AddAuthorization();

        return services;
    }
}
