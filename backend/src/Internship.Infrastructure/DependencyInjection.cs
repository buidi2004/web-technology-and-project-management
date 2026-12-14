using Internship.Application.Abstractions;
using Internship.Application.Common.Options;
using Internship.Infrastructure.BackgroundJobs;
using Internship.Infrastructure.Blockchain;
using Internship.Infrastructure.Identity;
using Internship.Infrastructure.Storage;
using Internship.Infrastructure.Persistence;
using Internship.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Internship.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Thiếu ConnectionStrings:Default trong cấu hình");

        services.AddDbContextPool<AppDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()),
            poolSize: 128);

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
