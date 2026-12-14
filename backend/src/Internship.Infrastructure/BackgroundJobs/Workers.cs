using Internship.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Internship.Infrastructure.BackgroundJobs;

/// <summary>Vòng lặp nền dùng PeriodicTimer: dừng sạch sẽ và không nuốt lỗi/cancellation.</summary>
internal static class WorkerLoop
{
    public static async Task RunAsync(
        TimeSpan initialDelay,
        TimeSpan interval,
        Func<CancellationToken, Task> work,
        ILogger logger,
        string name,
        CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(initialDelay, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        using var timer = new PeriodicTimer(interval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await work(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "{Worker}: tác vụ nền thất bại", name);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Ứng dụng đang dừng.
        }
    }
}

/// <summary>Blockchain worker: ghi bất đồng bộ, không chặn giao diện (BR-20).</summary>
public sealed class BlockchainWorker(IServiceScopeFactory scopes, ILogger<BlockchainWorker> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        WorkerLoop.RunAsync(
            TimeSpan.FromSeconds(10),
            TimeSpan.FromSeconds(15),
            async ct =>
            {
                using var scope = scopes.CreateScope();
                var n = await scope.ServiceProvider.GetRequiredService<BlockchainService>().ProcessQueueAsync(ct);
                if (n > 0) logger.LogInformation("Đã ghi {Count} bản ghi lên blockchain", n);
            },
            logger,
            "Blockchain worker",
            stoppingToken);
}

public sealed class MaintenanceWorker(IServiceScopeFactory scopes, ILogger<MaintenanceWorker> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        WorkerLoop.RunAsync(
            TimeSpan.FromSeconds(20),
            TimeSpan.FromMinutes(5),
            async ct =>
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<MaintenanceService>().RunAsync(ct);
            },
            logger,
            "Maintenance worker",
            stoppingToken);
}
