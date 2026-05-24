using Xiuxian.Game.Abstractions.Messages;

namespace Xiuxian.Game.Abstractions.Pipeline;

public interface IMessagePipeline
{
    ValueTask EnqueueAsync(InboundMessage message, CancellationToken cancellationToken = default);
}
