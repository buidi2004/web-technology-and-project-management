using Internship.Application.Common.Options;
using Internship.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Internship.Infrastructure.BackgroundJobs;

/// <summary>Worker nền xử lý hàng đợi OCR P1 từ bảng document_extraction_jobs (không cần Redis).</summary>
public sealed class DocumentExtractionWorker(
    IServiceScopeFactory scopes,
    IOptions<DocumentExtractionOptions> options,
    ILogger<DocumentExtractionWorker> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervalSeconds = Math.Clamp(options.Value.WorkerPollSeconds, 5, 120);
        return WorkerLoop.RunAsync(
            TimeSpan.FromSeconds(12),
            TimeSpan.FromSeconds(intervalSeconds),
            async ct =>
            {
                using var scope = scopes.CreateScope();
                var n = await scope.ServiceProvider.GetRequiredService<DocumentExtractionService>()
                    .ProcessPendingAsync(maxItems: 1, ct);
                if (n > 0) logger.LogInformation("DocumentExtractionWorker đã xử lý {Count} tác vụ OCR", n);
            },
            logger,
            "Document extraction worker",
            stoppingToken);
    }
}
