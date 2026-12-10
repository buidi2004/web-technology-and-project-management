using Ctxh.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Ctxh.Infrastructure.BackgroundJobs;

/// <summary>Blockchain worker: ghi bất đồng bộ, không chặn giao diện (BR-20).</summary>
public sealed class BlockchainWorker(IServiceScopeFactory scopes, ILogger<BlockchainWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        await Task.Delay(TimeSpan.FromSeconds(10), stop);
        while (!stop.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var n = await scope.ServiceProvider.GetRequiredService<BlockchainService>().ProcessQueueAsync(stop);
                if (n > 0) logger.LogInformation("Đã ghi {Count} bản ghi lên blockchain", n);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { logger.LogError(ex, "Blockchain worker lỗi"); }
            await Task.Delay(TimeSpan.FromSeconds(15), stop).ContinueWith(_ => { });
        }
    }
}

public sealed class MaintenanceWorker(IServiceScopeFactory scopes, ILogger<MaintenanceWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        await Task.Delay(TimeSpan.FromSeconds(20), stop);
        while (!stop.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                scope.ServiceProvider.GetRequiredService<Ctxh.Application.Abstractions.ICurrentUserService>();
                await scope.ServiceProvider.GetRequiredService<MaintenanceService>().RunAsync(stop);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { logger.LogError(ex, "Maintenance worker lỗi"); }
            await Task.Delay(TimeSpan.FromMinutes(5), stop).ContinueWith(_ => { });
        }
    }
}
