using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Internship.Applications;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using MySql.Data.MySqlClient;
using Scalar.AspNetCore;
using TV4;

var server = await DemoHost.CreateAsync(args);
await server.RunAsync();

public static class DemoHost
{
    public static async Task<WebApplication> CreateAsync(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        if (!builder.Environment.IsDevelopment())
            throw new InvalidOperationException("TV4 fixtures are allowed only in Development.");
        var password = builder.Configuration["TV4_PASSWORD"] ?? throw new InvalidOperationException("Missing TV4_PASSWORD.");
        var database = builder.Configuration["TV4_DB"] == "test" ? "internship_tv4_test" : "internship_tv4";
        var cs = new MySqlConnectionStringBuilder
        {
            Server = "127.0.0.1", Port = 3384, Database = database, UserID = "tv4", Password = password,
            CharacterSet = "utf8mb4"
        };
        builder.Logging.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.Warning);
        builder.Services.AddDbContext<DemoDb>(o => o.UseMySQL(cs.ConnectionString));
        builder.Services.AddScoped<DemoPorts>()
            .AddScoped<IUserReadPort>(s => s.GetRequiredService<DemoPorts>())
            .AddScoped<IStudentReadPort>(s => s.GetRequiredService<DemoPorts>())
            .AddScoped<ICvReadPort>(s => s.GetRequiredService<DemoPorts>())
            .AddScoped<IPostReadPort>(s => s.GetRequiredService<DemoPorts>())
            .AddApplications<DemoDb>();
        builder.Services.AddOpenApi(options => options.AddDocumentTransformer((doc, _, _) =>
        {
            doc.Info.Title = "Ứng tuyển và xác nhận thực tập · M4";
            doc.AddComponent("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT"
            });
            foreach (var path in doc.Paths.Where(p => p.Key.StartsWith("/api/v1/", StringComparison.Ordinal)))
                foreach (var op in path.Value.Operations!.Values)
                    op.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", doc)] = [] }];
            return Task.CompletedTask;
        }));
        var key = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
        {
            o.MapInboundClaims = false;
            o.TokenValidationParameters = new()
            {
                ValidIssuer = "tv4-local", ValidAudience = "tv4", IssuerSigningKey = key,
                ValidateIssuerSigningKey = true, RoleClaimType = "role", ClockSkew = TimeSpan.Zero
            };
            o.Events = new JwtBearerEvents
            {
                OnTokenValidated = async context =>
                {
                    var principal = context.Principal!;
                    var db = context.HttpContext.RequestServices.GetRequiredService<DemoDb>();
                    var id = Guid.Parse(principal.FindFirstValue("sub")!);
                    var user = await db.Set<Account>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
                    if (user?.Status != "ACTIVE" || principal.FindFirstValue("ver") != user.TokenVersion.ToString()
                        || principal.FindFirstValue("role") != user.Role) context.Fail("Inactive session");
                }
            };
        });
        builder.Services.AddAuthorization();
        var app = builder.Build();
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DemoDb>();
            await db.Database.EnsureCreatedAsync();
            await db.SeedAsync();
            if (builder.Configuration["TV4_RESET_TEST"] == "true") await db.ResetTestAsync();
            _ = DemoPdf.Bytes.Length;
        }
        app.UseRouting();
        app.UseApplicationErrors();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapApplications();
        app.MapOpenApi();
        app.MapScalarApiReference();
        app.MapPost("/dev/session/{number:int}", async (int number, DemoDb db, HttpContext ctx) =>
        {
            ctx.Response.Headers.CacheControl = "no-store";
            if (number is < 1 or > 6) return Results.NotFound();
            var user = await db.Set<Account>().FindAsync(DemoDb.Key(number));
            if (user?.Status != "ACTIVE") return Results.Unauthorized();
            var token = new JwtSecurityToken("tv4-local", "tv4",
                [new("sub", user.Id.ToString()), new("role", user.Role), new("ver", user.TokenVersion.ToString())],
                expires: DateTime.UtcNow.AddMinutes(30), signingCredentials: new(key, SecurityAlgorithms.HmacSha256));
            return Results.Ok(new { accessToken = new JwtSecurityTokenHandler().WriteToken(token), user.Role });
        });
        app.MapGet("/api/v1/students/me/cvs", async (ClaimsPrincipal user, DemoDb db) =>
        {
            var id = Guid.Parse(user.FindFirstValue("sub")!);
            var rows = await db.Set<Cv>().Where(x => x.StudentUserId == id && x.ArchivedAt == null)
                .OrderBy(x => x.Id).ToListAsync();
            return new PageDto<CvRef>(rows.Select(DemoPorts.Ref).ToList(), 1, 20, rows.Count);
        }).RequireAuthorization(p => p.RequireRole("STUDENT"));
        return app;
    }
}
