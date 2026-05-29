using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using Xiuxian.Game.Abstractions.Logging;

namespace Xiuxian.Infrastructure.Logging;

public sealed class ChannelLogBroadcaster : ILogBroadcaster
{
    /// <summary>内存中保留的最近条目（供打开日志页快照；不含大体积 Detail）。</summary>
    public const int DefaultRecentCap = 600;

    private readonly ConcurrentDictionary<Guid, Channel<LogEntry>> _subscribers = new();
    private readonly ConcurrentQueue<LogEntry> _recent = new();
    private readonly int _maxRecentEntries;

    public ChannelLogBroadcaster(int maxRecentEntries = DefaultRecentCap) =>
        _maxRecentEntries = Math.Max(100, maxRecentEntries);

    public void Publish(LogEntry entry)
    {
        entry = SanitizeForMemory(entry);

        _recent.Enqueue(entry);
        while (_recent.Count > _maxRecentEntries && _recent.TryDequeue(out _))
        {
        }

        foreach (var (id, channel) in _subscribers)
        {
            if (!channel.Writer.TryWrite(entry))
                _subscribers.TryRemove(id, out _);
        }
    }

    public IReadOnlyList<LogEntry> GetRecentSnapshot(int maxEntries = 500)
    {
        var cap = Math.Max(1, maxEntries);
        var all = _recent.ToArray();
        if (all.Length <= cap)
            return all;

        return all.AsSpan(all.Length - cap).ToArray();
    }

    public async IAsyncEnumerable<LogEntry> SubscribeAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var channel = Channel.CreateBounded<LogEntry>(new BoundedChannelOptions(1000)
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

    private static LogEntry SanitizeForMemory(LogEntry entry)
    {
        if (entry.Category is not (LogCategory.HookRecv or LogCategory.HookSend))
            return entry;

        if (entry.Detail is null)
            return entry;

        return entry with { Detail = null };
    }
}
