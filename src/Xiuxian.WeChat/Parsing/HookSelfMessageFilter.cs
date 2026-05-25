using System.Text.Json;
using Xiuxian.Game.Abstractions.Messages;
using Xiuxian.Infrastructure.Configuration;

namespace Xiuxian.WeChat.Parsing;

/// <summary>按 <see cref="HookOptions.FilterSelfMessages"/> 与 <see cref="HookOptions.SelfWxId"/> 拦截机器人自身消息，防止自回复循环。</summary>
public static class HookSelfMessageFilter
{
    public static bool ShouldDrop(string rawFrame, HookOptions options, string? inboundDetailPath)
    {
        if (!options.FilterSelfMessages)
            return false;

        if (IsPersonalSendCallbackPath(inboundDetailPath))
            return true;

        if (TryReadAccountWxid(rawFrame, out var accountWxid) &&
            !string.IsNullOrWhiteSpace(accountWxid))
        {
            if (!string.IsNullOrWhiteSpace(options.SelfWxId) &&
                string.Equals(accountWxid, options.SelfWxId, StringComparison.OrdinalIgnoreCase))
                return true;

            if (TryReadSenderWxId(rawFrame, out var sender) &&
                string.Equals(sender, accountWxid, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        if (string.IsNullOrWhiteSpace(options.SelfWxId))
            return false;

        if (TryReadSenderWxId(rawFrame, out var senderWxId) &&
            string.Equals(senderWxId, options.SelfWxId, StringComparison.OrdinalIgnoreCase))
            return true;

        if (TryReadFromUser(rawFrame, out var fromUser) &&
            string.Equals(fromUser, options.SelfWxId, StringComparison.OrdinalIgnoreCase))
            return true;

        return false;
    }

    /// <summary>供解析器在 FilterSelfMessages 开启时使用的有效 SelfWxId（配置优先，其次帧内 account_wxid）。</summary>
    public static string? ResolveEffectiveSelfWxId(string rawFrame, HookOptions options)
    {
        if (!options.FilterSelfMessages)
            return null;

        if (!string.IsNullOrWhiteSpace(options.SelfWxId))
            return options.SelfWxId.Trim();

        return TryReadAccountWxid(rawFrame, out var wx) ? wx : null;
    }

    public static bool IsSelfSender(InboundMessage message, HookOptions options)
    {
        if (!options.FilterSelfMessages || string.IsNullOrWhiteSpace(options.SelfWxId))
            return false;

        return string.Equals(message.SenderWxId, options.SelfWxId, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsPersonalSendCallbackPath(string? path) =>
        !string.IsNullOrEmpty(path) &&
        path.Contains("个人发送", StringComparison.Ordinal);

    private static bool TryReadAccountWxid(string raw, out string? wxid)
    {
        wxid = null;
        try
        {
            using var doc = JsonDocument.Parse(raw);
            wxid = ReadString(doc.RootElement, "account_wxid");
            return !string.IsNullOrWhiteSpace(wxid);
        }
        catch
        {
            return false;
        }
    }

    private static bool TryReadSenderWxId(string raw, out string? sender)
    {
        sender = null;
        try
        {
            using var doc = JsonDocument.Parse(raw);
            var root = doc.RootElement;
            var chatId = ReadStringUser(root, "fromUserName") ?? ReadString(root, "from") ?? "";
            if (string.IsNullOrWhiteSpace(chatId))
                return false;

            var isGroup = chatId.EndsWith("@chatroom", StringComparison.OrdinalIgnoreCase);
            if (isGroup)
            {
                sender = ReadNestedString(root, "member_info", "userName")
                         ?? ExtractSenderFromContent(ReadContentString(root));
            }
            else
                sender = chatId;

            return !string.IsNullOrWhiteSpace(sender);
        }
        catch
        {
            return false;
        }
    }

    private static bool TryReadFromUser(string raw, out string? from)
    {
        from = null;
        try
        {
            using var doc = JsonDocument.Parse(raw);
            from = ReadStringUser(doc.RootElement, "fromUserName") ?? ReadString(doc.RootElement, "from");
            return !string.IsNullOrWhiteSpace(from);
        }
        catch
        {
            return false;
        }
    }

    private static string? ReadString(JsonElement root, string name) =>
        root.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null;

    private static string? ReadStringUser(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var p)) return null;
        if (p.ValueKind == JsonValueKind.String) return p.GetString();
        if (p.TryGetProperty("String", out var s)) return s.GetString();
        return null;
    }

    private static string? ReadNestedString(JsonElement root, string obj, string prop)
    {
        if (!root.TryGetProperty(obj, out var o)) return null;
        return ReadString(o, prop);
    }

    private static string? ReadContentString(JsonElement root)
    {
        if (!root.TryGetProperty("content", out var c)) return null;
        if (c.ValueKind == JsonValueKind.String) return c.GetString();
        if (c.TryGetProperty("String", out var s)) return s.GetString();
        return null;
    }

    private static string ExtractSenderFromContent(string? content)
    {
        if (string.IsNullOrEmpty(content)) return "";
        var idx = content.IndexOf(':');
        if (idx <= 0) return "";
        var head = content[..idx].Trim();
        return head.Contains('@') || head.StartsWith("wxid_", StringComparison.OrdinalIgnoreCase) ? head : "";
    }
}
