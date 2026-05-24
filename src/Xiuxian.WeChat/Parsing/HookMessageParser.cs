using System.Text.Json;
using System.Text.RegularExpressions;
using Xiuxian.Game.Abstractions.Messages;
using Xiuxian.WeChat.Models;

namespace Xiuxian.WeChat.Parsing;

public static partial class HookMessageParser
{
    private static readonly Regex SenderPrefixRegex = new(@"^([\w\-]+):\s*", RegexOptions.Compiled);

    public static InboundMessage? TryParse(string rawJson, string? selfWxId = null)
    {
        HookMessageDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<HookMessageDto>(rawJson);
        }
        catch
        {
            return null;
        }

        if (dto is null) return null;

        if (!int.TryParse(dto.MsgType, out var msgType))
            return null;

        if (msgType != 1) return null;

        var chatId = dto.FromUserName?.String ?? "";
        if (string.IsNullOrWhiteSpace(chatId)) return null;

        var isGroup = chatId.EndsWith("@chatroom", StringComparison.OrdinalIgnoreCase);
        var text = (dto.RealContent ?? dto.Content?.String ?? "").Trim();
        if (string.IsNullOrEmpty(text)) return null;

        var senderWxId = isGroup
            ? (dto.MemberInfo?.UserName ?? ExtractSenderFromContent(dto.Content?.String, chatId))
            : chatId;

        if (string.IsNullOrWhiteSpace(senderWxId)) return null;

        if (!string.IsNullOrEmpty(selfWxId) &&
            string.Equals(senderWxId, selfWxId, StringComparison.OrdinalIgnoreCase))
            return null;

        var messageId = dto.NewMsgId ?? dto.MsgId ?? Guid.NewGuid().ToString("N");

        return new InboundMessage
        {
            MessageId = messageId,
            ChatId = chatId,
            SenderWxId = senderWxId,
            SenderNick = dto.MemberInfo?.NickName ?? dto.SenderNick,
            Text = text,
            IsGroup = isGroup,
            MsgType = msgType,
            ReceivedAt = DateTimeOffset.UtcNow,
            RawJson = rawJson
        };
    }

    private static string ExtractSenderFromContent(string? content, string chatId)
    {
        if (string.IsNullOrEmpty(content)) return "";
        var m = SenderPrefixRegex.Match(content);
        return m.Success ? m.Groups[1].Value : "";
    }
}
