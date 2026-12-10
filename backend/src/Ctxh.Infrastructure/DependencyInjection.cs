using Ctxh.Application.Abstractions;
using Ctxh.Application.Common.Options;
using Ctxh.Infrastructure.BackgroundJobs;
using Ctxh.Infrastructure.Blockchain;
using Ctxh.Infrastructure.Identity;
using Ctxh.Infrastructure.Storage;
using Ctxh.Infrastructure.Persistence;
using Ctxh.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ctxh.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Thiếu ConnectionStrings:Default trong cấu hình");

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<DbSeeder>();

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IJwtService, JwtService>();

        services.AddSingleton<IFileStorage, LocalFileStorage>();
        var useSimulation = configuration.GetValue("Blockchain:UseSimulation", false);
        if (useSimulation)
        {
            services.AddSingleton<IBlockchainGateway, SimulatedBlockchainGateway>();
        }
        else
        {
            services.AddSingleton<IBlockchainGateway, PolygonAmoyBlockchainGateway>();
        }
        services.AddHostedService<BlockchainWorker>();
        services.AddHostedService<MaintenanceWorker>();

        return services;
    }
}
