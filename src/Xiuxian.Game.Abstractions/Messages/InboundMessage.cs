namespace Xiuxian.Game.Abstractions.Messages;

/// <summary>标准化后的入站微信消息（由 Hook 回调解析）。</summary>
public sealed class InboundMessage
{
    public required string MessageId { get; init; }
    public required string ChatId { get; init; }
    public required string SenderWxId { get; init; }
    public string? SenderNick { get; init; }
    public required string Text { get; init; }
    public bool IsGroup { get; init; }
    public int MsgType { get; init; }
    public DateTimeOffset ReceivedAt { get; init; }
    public IReadOnlyList<string> MentionedWxIds { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> MentionedNames { get; init; } = Array.Empty<string>();
    public string RawJson { get; init; } = "";
}
