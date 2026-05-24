namespace Xiuxian.Game.Abstractions.Messages;

public sealed class OutboundMessage
{
    public required string ChatId { get; init; }
    public required string Text { get; init; }
    public IReadOnlyList<string>? AtWxIds { get; init; }
}
