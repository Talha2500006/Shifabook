using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using ShifaBook.Application.Interfaces;
using ShifaBook.Domain.Enums;
using ShifaBook.Infrastructure.Data;

namespace ShifaBook.Api.Workers;

public record ReminderJob(Guid NotificationId);

public class ReminderQueue : IReminderQueue
{
    private readonly Channel<ReminderJob> _channel = Channel.CreateUnbounded<ReminderJob>();

    public ValueTask EnqueueAsync(Guid notificationId, CancellationToken ct = default)
        => _channel.Writer.WriteAsync(new ReminderJob(notificationId), ct);

    public IAsyncEnumerable<ReminderJob> ReadAllAsync(CancellationToken ct)
        => _channel.Reader.ReadAllAsync(ct);
}

public class ReminderWorker : BackgroundService
{
    private readonly ReminderQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ReminderWorker> _logger;

    public ReminderWorker(
        ReminderQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<ReminderWorker> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Outbox pattern: re-enqueue any Pending notifications on startup
        await RequeuePendingAsync(stoppingToken);

        await foreach (var job in _queue.ReadAllAsync(stoppingToken))
        {
            await ProcessWithRetryAsync(job.NotificationId, stoppingToken);
        }
    }

    private async Task RequeuePendingAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var pendingIds = await db.Notifications
                .Where(n => n.Status == NotificationStatus.Pending)
                .Select(n => n.Id)
                .ToListAsync(ct);

            foreach (var id in pendingIds)
            {
                await _queue.EnqueueAsync(id, ct);
            }

            if (pendingIds.Count > 0)
            {
                _logger.LogInformation("Outbox re-enqueued {Count} pending reminder(s).", pendingIds.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not re-enqueue pending notifications on startup.");
        }
    }

    private async Task ProcessWithRetryAsync(Guid notificationId, CancellationToken ct)
    {
        const int maxAttempts = 3;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var notification = await db.Notifications.FirstOrDefaultAsync(n => n.Id == notificationId, ct);
                if (notification is null || notification.Status != NotificationStatus.Pending)
                {
                    return;
                }

                // In-app reminder delivery: mark Sent
                notification.Status = NotificationStatus.Sent;
                await db.SaveChangesAsync(ct);
                _logger.LogInformation("Reminder {NotificationId} marked Sent on attempt {Attempt}.", notificationId, attempt);
                return;
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "Reminder {NotificationId} failed on attempt {Attempt}.", notificationId, attempt);
                if (attempt < maxAttempts)
                {
                    await Task.Delay(TimeSpan.FromSeconds(attempt * 2), ct);
                }
                else
                {
                    await MarkFailedAsync(notificationId, ct);
                }
            }
        }
    }

    private async Task MarkFailedAsync(Guid notificationId, CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var notification = await db.Notifications.FirstOrDefaultAsync(n => n.Id == notificationId, ct);
            if (notification is not null)
            {
                notification.Status = NotificationStatus.Failed;
                await db.SaveChangesAsync(ct);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to mark reminder {NotificationId} as Failed.", notificationId);
        }
    }
}
