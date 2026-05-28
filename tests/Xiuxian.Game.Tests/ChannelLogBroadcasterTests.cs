using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Logging;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class ChannelLogBroadcasterTests
{
    [Fact]
    public async Task Publish_DeliversSameEntryToAllSubscribers()
    {
        var broadcaster = new ChannelLogBroadcaster();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        var first = ReadOneAsync(broadcaster, cts.Token);
        var second = ReadOneAsync(broadcaster, cts.Token);
        await Task.Delay(100, cts.Token);

        var entry = new LogEntry(DateTimeOffset.UtcNow, LogCategory.HookRecv, "INFO", "hook message");
        broadcaster.Publish(entry);

        Assert.Equal("hook message", (await first).Message);
        Assert.Equal("hook message", (await second).Message);
    }

    private static async Task<LogEntry> ReadOneAsync(ChannelLogBroadcaster broadcaster, CancellationToken cancellationToken)
    {
        await foreach (var entry in broadcaster.SubscribeAsync(cancellationToken))
            return entry;

        throw new InvalidOperationException("Subscriber completed before receiving a log entry.");
    }
}
