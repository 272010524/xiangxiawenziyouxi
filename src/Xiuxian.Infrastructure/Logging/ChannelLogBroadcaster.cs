using System.Threading.Channels;
using Xiuxian.Game.Abstractions.Logging;

namespace Xiuxian.Infrastructure.Logging;

public sealed class ChannelLogBroadcaster : ILogBroadcaster
{
    private readonly Channel<LogEntry> _channel =
        Channel.CreateBounded<LogEntry>(new BoundedChannelOptions(10_000)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = false,
            SingleWriter = false
        });

    public void Publish(LogEntry entry) => _channel.Writer.TryWrite(entry);

    public async IAsyncEnumerable<LogEntry> SubscribeAsync([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var item in _channel.Reader.ReadAllAsync(cancellationToken))
            yield return item;
    }
}
