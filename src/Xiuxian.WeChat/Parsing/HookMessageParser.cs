using System.Text.Json;
using System.Text.RegularExpressions;
using Xiuxian.Game.Abstractions.Messages;
using Xiuxian.WeChat.Models;

namespace Xiuxian.WeChat.Parsing;

public static partial class HookMessageParser
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
    };

    private static readonly Regex SenderPrefixRegex = new(@"^([\w\-@]+):\s*", RegexOptions.Compiled);
    private static readonly Regex MentionNameRegex = new(@"@([^\s#，,：:]+)", RegexOptions.Compiled);

    /// <summary>从任意 Hook JSON 提取可读的日志摘要（所有消息类型）。</summary>
    public static string DescribeForLog(string rawJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(rawJson);
            var root = doc.RootElement;
            var msgType = ReadMsgType(root);
            var from = ReadStringUser(root, "fromUserName") ?? ReadString(root, "from") ?? "?";
            var isGroup = from.EndsWith("@chatroom", StringComparison.OrdinalIgnoreCase);
            var nick = ReadString(root, "sender_nick")
                       ?? ReadNestedString(root, "member_info", "nickName")
                       ?? "";
            var sender = isGroup
                ? ReadNestedString(root, "member_info", "userName") ?? ExtractSenderFromContent(ReadContentString(root))
                : from;
            var text = ReadString(root, "real_content")
                       ?? ReadContentString(root)
                       ?? ReadString(root, "pushContent")
                       ?? "";
            if (text.Length > 200) text = text[..200] + "…";
            var typeName = MsgTypeName(msgType);
            return $"[{typeName}] 群:{isGroup} | 会话:{from} | 发送:{nick}({sender}) | {text}";
        }
        catch
        {
            var preview = rawJson.Length > 120 ? rawJson[..120] + "…" : rawJson;
            return $"[非JSON或损坏] {preview}";
        }
    }

    public static InboundMessage? TryParse(string rawJson, string? selfWxId = null)
    {
        HookMessageDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<HookMessageDto>(rawJson, JsonOpts);
        }
        catch
        {
            return TryParseWithJsonDocument(rawJson, selfWxId);
        }

        if (dto is null) return TryParseWithJsonDocument(rawJson, selfWxId);

        var msgType = ParseMsgTypeString(dto.MsgType);
        if (msgType is null or not 1) return null;

        var chatId = dto.FromUserName?.String ?? dto.From ?? "";
        if (string.IsNullOrWhiteSpace(chatId)) return null;

        var isGroup = chatId.EndsWith("@chatroom", StringComparison.OrdinalIgnoreCase);
        var text = (dto.RealContent ?? dto.Content?.String ?? "").Trim();
        if (string.IsNullOrEmpty(text)) return null;

        var senderWxId = isGroup
            ? (dto.MemberInfo?.UserName ?? ExtractSenderFromContent(dto.Content?.String))
            : chatId;

        if (string.IsNullOrWhiteSpace(senderWxId)) return null;

        if (!string.IsNullOrEmpty(selfWxId) &&
            string.Equals(senderWxId, selfWxId, StringComparison.OrdinalIgnoreCase))
            return null;

        return BuildInbound(rawJson, chatId, senderWxId, dto.MemberInfo?.NickName ?? dto.SenderNick, text, isGroup, msgType.Value);
    }

    private static InboundMessage? TryParseWithJsonDocument(string rawJson, string? selfWxId)
    {
        try
        {
            using var doc = JsonDocument.Parse(rawJson);
            var root = doc.RootElement;
            var msgType = ReadMsgType(root);
            if (msgType != 1) return null;

            var chatId = ReadStringUser(root, "fromUserName") ?? ReadString(root, "from") ?? "";
            if (string.IsNullOrWhiteSpace(chatId)) return null;

            var isGroup = chatId.EndsWith("@chatroom", StringComparison.OrdinalIgnoreCase);
            var text = (ReadString(root, "real_content") ?? ReadContentString(root) ?? "").Trim();
            if (string.IsNullOrEmpty(text)) return null;

            var senderWxId = isGroup
                ? ReadNestedString(root, "member_info", "userName") ?? ExtractSenderFromContent(ReadContentString(root))
                : chatId;
            if (string.IsNullOrWhiteSpace(senderWxId)) return null;

            if (!string.IsNullOrEmpty(selfWxId) &&
                string.Equals(senderWxId, selfWxId, StringComparison.OrdinalIgnoreCase))
                return null;

            var nick = ReadString(root, "sender_nick") ?? ReadNestedString(root, "member_info", "nickName");
            return BuildInbound(rawJson, chatId, senderWxId, nick, text, isGroup, msgType);
        }
        catch
        {
            return null;
        }
    }

    private static InboundMessage BuildInbound(
        string raw, string chatId, string senderWxId, string? nick, string text, bool isGroup, int msgType)
    {
        string messageId;
        try
        {
            using var doc = JsonDocument.Parse(raw);
            var root = doc.RootElement;
            messageId = ReadString(root, "newMsgId") ?? ReadString(root, "msgId") ?? Guid.NewGuid().ToString("N");
        }
        catch
        {
            messageId = Guid.NewGuid().ToString("N");
        }

        var (mentionedWxIds, mentionedNames) = ExtractMentions(raw, text);
        return new InboundMessage
        {
            MessageId = messageId,
            ChatId = chatId,
            SenderWxId = senderWxId,
            SenderNick = nick,
            Text = text,
            IsGroup = isGroup,
            MsgType = msgType,
            ReceivedAt = DateTimeOffset.UtcNow,
            MentionedWxIds = mentionedWxIds,
            MentionedNames = mentionedNames,
            RawJson = raw
        };
    }

    private static (IReadOnlyList<string> WxIds, IReadOnlyList<string> Names) ExtractMentions(string raw, string text)
    {
        var wxIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var names = MentionNameRegex.Matches(text)
            .Select(x => x.Groups[1].Value.Trim())
            .Where(x => x.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        try
        {
            using var doc = JsonDocument.Parse(raw);
            CollectMentionWxIds(doc.RootElement, wxIds);
        }
        catch
        {
            // 宽松解析：Hook 版本不统一，提及信息缺失时允许只保留文本昵称。
        }

        return (wxIds.ToList(), names);
    }

    private static void CollectMentionWxIds(JsonElement element, HashSet<string> wxIds)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var prop in element.EnumerateObject())
                {
                    var name = prop.Name.ToLowerInvariant();
                    if (IsMentionProperty(name))
                        CollectMentionValue(prop.Value, wxIds);
                    else
                        CollectMentionWxIds(prop.Value, wxIds);
                }
                break;
            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                    CollectMentionWxIds(item, wxIds);
                break;
        }
    }

    private static bool IsMentionProperty(string name) =>
        name is "atuserlist" or "at_user_list" or "atwxids" or "at_wxids" or "wxids" or "atlist" or "at_list"
        || (name.Contains("at") && (name.Contains("wxid") || name.Contains("userlist")));

    private static void CollectMentionValue(JsonElement value, HashSet<string> wxIds)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.String:
                AddMentionTokens(value.GetString(), wxIds);
                break;
            case JsonValueKind.Array:
                foreach (var item in value.EnumerateArray())
                    CollectMentionValue(item, wxIds);
                break;
            case JsonValueKind.Object:
                foreach (var key in new[] { "wxid", "userName", "username", "user" })
                {
                    if (value.TryGetProperty(key, out var p) && p.ValueKind == JsonValueKind.String)
                        AddMentionTokens(p.GetString(), wxIds);
                }
                foreach (var prop in value.EnumerateObject())
                    CollectMentionValue(prop.Value, wxIds);
                break;
        }
    }

    private static void AddMentionTokens(string? value, HashSet<string> wxIds)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        foreach (var token in value.Split([',', ';', ' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (token.StartsWith("wxid_", StringComparison.OrdinalIgnoreCase) ||
                token.Contains("@openim", StringComparison.OrdinalIgnoreCase))
                wxIds.Add(token);
        }
    }

    private static int? ParseMsgTypeString(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        return int.TryParse(s, out var n) ? n : null;
    }

    private static int ReadMsgType(JsonElement root)
    {
        if (root.TryGetProperty("msgType", out var p))
        {
            if (p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out var n)) return n;
            if (p.ValueKind == JsonValueKind.String && int.TryParse(p.GetString(), out var ns)) return ns;
        }
        return 0;
    }

    private static string? ReadStringUser(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var p)) return null;
        if (p.ValueKind == JsonValueKind.String) return p.GetString();
        if (p.TryGetProperty("String", out var s)) return s.GetString();
        return null;
    }

    private static string? ReadString(JsonElement root, string name) =>
        root.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null;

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
        var m = SenderPrefixRegex.Match(content);
        return m.Success ? m.Groups[1].Value : "";
    }

    private static string MsgTypeName(int t) => t switch
    {
        1 => "文本",
        3 => "图片",
        34 => "语音",
        43 => "视频",
        47 => "表情",
        49 => "链接/文件",
        10000 => "系统",
        _ => $"类型{t}"
    };
}
