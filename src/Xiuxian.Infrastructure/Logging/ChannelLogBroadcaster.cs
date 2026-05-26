using System.Collections.Concurrent;
using System.Threading.Channels;
using Xiuxian.Game.Abstractions.Logging;

namespace Xiuxian.Infrastructure.Logging;

public sealed class ChannelLogBroadcaster : ILogBroadcaster
{
    private const int MaxRecentEntries = 500;

    private readonly Channel<LogEntry> _channel =
        Channel.CreateBounded<LogEntry>(new BoundedChannelOptions(10_000)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = false,
            SingleWriter = false
        });

    private readonly ConcurrentQueue<LogEntry> _recent = new();

    public void Publish(LogEntry entry)
    {
        _channel.Writer.TryWrite(entry);
        _recent.Enqueue(entry);
        while (_recent.Count > MaxRecentEntries && _recent.TryDequeue(out _))
        {
        }
    }

    public IReadOnlyList<LogEntry> GetRecentSnapshot()
    {
        return _recent.ToArray();
    }

    public async IAsyncEnumerable<LogEntry> SubscribeAsync([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var item in _channel.Reader.ReadAllAsync(cancellationToken))
            yield return item;
    }
}
