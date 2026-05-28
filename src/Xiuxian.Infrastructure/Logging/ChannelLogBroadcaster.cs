using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Xiuxian.Game.Abstractions.Logging;

namespace Xiuxian.Infrastructure.Logging;

public sealed class ChannelLogBroadcaster : ILogBroadcaster
{
    private const int MaxRecentEntries = 10_000;

    private readonly ConcurrentDictionary<Guid, Channel<LogEntry>> _subscribers = new();
    private readonly ConcurrentQueue<LogEntry> _recent = new();

    public void Publish(LogEntry entry)
    {
        _recent.Enqueue(entry);
        while (_recent.Count > MaxRecentEntries && _recent.TryDequeue(out _))
        {
        }

        foreach (var (id, channel) in _subscribers)
        {
            if (!channel.Writer.TryWrite(entry))
                _subscribers.TryRemove(id, out _);
        }
    }

    public IReadOnlyList<LogEntry> GetRecentSnapshot()
    {
        return _recent.ToArray();
    }

    public async IAsyncEnumerable<LogEntry> SubscribeAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var channel = Channel.CreateBounded<LogEntry>(new BoundedChannelOptions(10_000)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });

        _subscribers[id] = channel;
        try
        {
            await foreach (var item in channel.Reader.ReadAllAsync(cancellationToken))
                yield return item;
        }
        finally
        {
            _subscribers.TryRemove(id, out _);
            channel.Writer.TryComplete();
        }
    }
}
