namespace Xiuxian.Game.Abstractions.Messages;

public static class OutboundReplyBuilder
{
    public static OutboundMessage ForPlayer(InboundMessage inbound, string text)
    {
        if (!inbound.IsGroup)
            return new OutboundMessage { ChatId = inbound.ChatId, Text = text };

        var nick = string.IsNullOrWhiteSpace(inbound.SenderNick) ? "道友" : inbound.SenderNick.Trim();
        return new OutboundMessage
        {
            ChatId = inbound.ChatId,
            Text = PrefixIfMissing(text, nick),
            AtWxIds = [inbound.SenderWxId]
        };
    }

    public static OutboundMessage ForWxId(string chatId, string wxId, string? nick, string text, bool isGroup)
    {
        if (!isGroup)
            return new OutboundMessage { ChatId = chatId, Text = text };

        var display = string.IsNullOrWhiteSpace(nick) ? "道友" : nick.Trim();
        return new OutboundMessage
        {
            ChatId = chatId,
            Text = PrefixIfMissing(text, display),
            AtWxIds = [wxId]
        };
    }

    private static string PrefixIfMissing(string text, string display)
    {
        return text.TrimStart().StartsWith('@') ? text : $"@{display}\n{text}";
    }
}
