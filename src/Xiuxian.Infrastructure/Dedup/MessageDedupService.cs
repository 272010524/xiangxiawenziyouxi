using Microsoft.EntityFrameworkCore;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Infrastructure.Dedup;

public sealed class MessageDedupService(XiuxianDbContext db)
{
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
            return true;
        }
        catch
        {
            return false;
        }
    }
}
