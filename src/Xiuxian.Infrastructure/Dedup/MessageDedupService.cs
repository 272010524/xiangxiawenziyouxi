using Microsoft.EntityFrameworkCore;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Infrastructure.Dedup;

public sealed class MessageDedupService(XiuxianDbContext db)
{
    private const int CleanupEveryProcessedMessages = 1000;
    private static long _processedSinceCleanup;
    private static DateTimeOffset _lastCleanupAt = DateTimeOffset.MinValue;

    public async Task<bool> TryMarkProcessedAsync(string messageId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(messageId)) return true;
        var exists = await db.MessageDedups.AsNoTracking()
            .AnyAsync(x => x.MessageId == messageId, ct);
        if (exists) return false;
        db.MessageDedups.Add(new Data.Entities.MessageDedupEntity
        {
            MessageId = messageId,
            ReceivedAt = DateTimeOffset.UtcNow
        });
        try
        {
            await db.SaveChangesAsync(ct);
            await CleanupIfDueAsync(ct);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private async Task CleanupIfDueAsync(CancellationToken ct)
    {
        var processed = Interlocked.Increment(ref _processedSinceCleanup);
        var now = DateTimeOffset.UtcNow;
        if (processed % CleanupEveryProcessedMessages != 0 &&
            now - _lastCleanupAt < TimeSpan.FromHours(6))
            return;

        _lastCleanupAt = now;
        var cutoff = now.AddDays(-7);
        try
        {
            await db.MessageDedups
                .Where(x => x.ReceivedAt < cutoff)
                .ExecuteDeleteAsync(ct);
        }
        catch
        {
            // Dedup cleanup must never block message processing.
        }
    }
}
