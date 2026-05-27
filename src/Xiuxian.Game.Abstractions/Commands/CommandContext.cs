using Xiuxian.Game.Abstractions.Messages;

namespace Xiuxian.Game.Abstractions.Commands;

public sealed class CommandContext
{
    public required InboundMessage Message { get; init; }
    public required string CommandName { get; init; }
    public IReadOnlyList<string> Args { get; init; } = Array.Empty<string>();
    public string? PlayerWxId => Message.SenderWxId;
    public string? FirstMentionedWxId => Message.MentionedWxIds.FirstOrDefault();
    public string? FirstMentionedName => Message.MentionedNames.FirstOrDefault();
}
