namespace Xiuxian.Game.Abstractions.Messages;

public static class OutboundReplyBuilder
{
    private static readonly string[] EmptyAtWxIds = Array.Empty<string>();

    public static OutboundMessage ForPlayer(InboundMessage inbound, string text)
    {
        var normalized = ReplyTextNormalizer.Normalize(text);
        return new OutboundMessage
        {
            ChatId = inbound.ChatId,
            Text = normalized,
            AtWxIds = EmptyAtWxIds
        };
    }

    public static OutboundMessage ForWxId(string chatId, string wxId, string? nick, string text, bool isGroup)
    {
        var normalized = ReplyTextNormalizer.Normalize(text);
        return new OutboundMessage
        {
            ChatId = chatId,
            Text = normalized,
            AtWxIds = EmptyAtWxIds
        };
    }

    /// <summary>显式 @ 指定成员时使用；普通命令回复请用 <see cref="ForPlayer"/>。</summary>
    public static OutboundMessage WithExplicitAt(string chatId, string text, params string[] atWxIds)
    {
        var normalized = ReplyTextNormalizer.Normalize(text);
        return new OutboundMessage
        {
            ChatId = chatId,
            Text = normalized,
            AtWxIds = atWxIds.Length > 0 ? atWxIds : EmptyAtWxIds
        };
    }
}
