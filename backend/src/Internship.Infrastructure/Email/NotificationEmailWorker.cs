using Internship.Application.Abstractions;
using Internship.Domain.Entities;
using Internship.Domain.Enums;
using Internship.Infrastructure.BackgroundJobs;
using Internship.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Internship.Infrastructure.Email;

public sealed class NotificationEmailWorker(
    IServiceScopeFactory scopes,
    IOptions<GmailSmtpOptions> options,
    ILogger<NotificationEmailWorker> logger) : BackgroundService
{
    private const int BatchSize = 25;

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.IsConfigured)
            logger.LogWarning("Gmail SMTP is not configured; email notifications will remain queued.");

        return WorkerLoop.RunAsync(
            TimeSpan.FromSeconds(15),
            TimeSpan.FromMinutes(1),
            ProcessPendingAsync,
            logger,
            "Notification email worker",
            stoppingToken);
    }

    private async Task ProcessPendingAsync(CancellationToken ct)
    {
        if (!options.Value.IsConfigured)
            return;

        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var sender = scope.ServiceProvider.GetRequiredService<INotificationEmailSender>();
        var retryBefore = DateTime.UtcNow.Subtract(NotificationEmailOutbox.RetryDelay);
        var pending = await (
            from delivery in db.NotificationEmailOutboxes.AsNoTracking()
            join notification in db.Notifications.AsNoTracking() on delivery.NotificationId equals notification.Id
            join user in db.Users.AsNoTracking() on notification.UserId equals user.Id
            where delivery.SentAt == null
                && (notification.Channel == NotificationChannel.Email || notification.Channel == NotificationChannel.Both)
                && delivery.AttemptCount < NotificationEmailOutbox.MaxAttempts
                && (delivery.LastAttemptAt == null || delivery.LastAttemptAt <= retryBefore)
            orderby delivery.CreatedAt
            select new
            {
                delivery.Id,
                delivery.AttemptCount,
                notification.Title,
                notification.Message,
                user.Email
            })
            .Take(BatchSize)
            .ToListAsync(ct);

        foreach (var item in pending)
        {
            var attemptedAt = DateTime.UtcNow;
            var claimed = await db.NotificationEmailOutboxes
                .Where(x => x.Id == item.Id
                    && x.SentAt == null
                    && x.AttemptCount < NotificationEmailOutbox.MaxAttempts
                    && (x.LastAttemptAt == null || x.LastAttemptAt <= retryBefore))
                .ExecuteUpdateAsync(update => update
                    .SetProperty(x => x.AttemptCount, x => x.AttemptCount + 1)
                    .SetProperty(x => x.LastAttemptAt, attemptedAt), ct);
            if (claimed == 0)
                continue;

            try
            {
                await sender.SendAsync(item.Email, item.Title, item.Message, ct);
                await db.NotificationEmailOutboxes
                    .Where(x => x.Id == item.Id && x.SentAt == null)
                    .ExecuteUpdateAsync(update => update.SetProperty(x => x.SentAt, DateTime.UtcNow), ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                var attempt = item.AttemptCount + 1;
                if (attempt >= NotificationEmailOutbox.MaxAttempts)
                    logger.LogError(ex, "Email notification {NotificationId} failed permanently after {AttemptCount} attempts.", item.Id, attempt);
                else
                    logger.LogWarning(ex, "Email notification {NotificationId} failed on attempt {AttemptCount}; it will be retried.", item.Id, attempt);
            }
        }
    }
}
