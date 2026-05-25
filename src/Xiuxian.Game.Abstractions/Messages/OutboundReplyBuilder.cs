namespace Xiuxian.Game.Abstractions.Messages;

/// <summary>群聊回复需配合 Hook send_at_text：wxids + 正文 @昵称 前缀。</summary>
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
            Text = $"@{nick}\n{text}",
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
            Text = $"@{display}\n{text}",
            AtWxIds = [wxId]
        };
    }
}
