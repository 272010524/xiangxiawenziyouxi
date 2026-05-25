using System.Text.Json;

namespace Xiuxian.WeChat.Parsing;

/// <summary>
/// 将 Hook 各类包装格式归一为可解析的消息 JSON。
/// </summary>
public static class HookPayloadNormalizer
{
    public static IReadOnlyList<string> ExtractMessageFrames(string raw)
    {
        raw = raw.Trim();
        if (raw.Length == 0)
            return [];

        if (raw[0] is '[')
        {
            try
            {
                using var doc = JsonDocument.Parse(raw);
                if (doc.RootElement.ValueKind == JsonValueKind.Array)
                {
                    var list = new List<string>();
                    foreach (var el in doc.RootElement.EnumerateArray())
                        list.Add(el.GetRawText());
                    return list;
                }
            }
            catch
            {
                // fall through
            }
        }

        try
        {
            using var doc = JsonDocument.Parse(raw);
            if (TryExpandPersonalSendList(doc.RootElement, out var personal))
                return personal;
        }
        catch
        {
            // fall through
        }

        var single = NormalizeSingle(raw);
        return string.IsNullOrEmpty(single) ? [] : [single];
    }

    /// <summary>自己发送的消息走「个人发送文本消息回调」，转为统一群/私聊帧。</summary>
    private static bool TryExpandPersonalSendList(JsonElement root, out List<string> frames)
    {
        frames = [];
        if (!root.TryGetProperty("list", out var list) || list.ValueKind != JsonValueKind.Array)
            return false;

        var selfWx = ReadString(root, "account_wxid");
        foreach (var item in list.EnumerateArray())
        {
            var text = ReadString(item, "content");
            var chatId = ReadStringUser(item, "toUserName");
            if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(chatId))
                continue;

            var msgType = item.TryGetProperty("type", out var t) && t.TryGetInt32(out var ti) ? ti.ToString() : "1";
            var payload = new Dictionary<string, object?>
            {
                ["msgType"] = msgType,
                ["fromUserName"] = new Dictionary<string, string?> { ["String"] = chatId },
                ["real_content"] = text,
                ["newMsgId"] = item.TryGetProperty("clientMsgId", out var cid) && cid.TryGetInt64(out var id)
                    ? id.ToString()
                    : Guid.NewGuid().ToString("N")
            };

            if (chatId.EndsWith("@chatroom", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(selfWx))
            {
                payload["member_info"] = new Dictionary<string, string?>
                {
                    ["userName"] = selfWx,
                    ["nickName"] = "我"
                };
            }

            frames.Add(JsonSerializer.Serialize(payload));
        }

        return frames.Count > 0;
    }

    private static string? ReadStringUser(JsonElement el, string name)
    {
        if (!el.TryGetProperty(name, out var p)) return null;
        if (p.ValueKind == JsonValueKind.String) return p.GetString();
        if (p.TryGetProperty("String", out var s)) return s.GetString();
        return null;
    }

    private static string? NormalizeSingle(string raw)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            var root = doc.RootElement;

            if (root.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object)
                return data.GetRawText();

            if (root.TryGetProperty("msg", out var msg) && msg.ValueKind == JsonValueKind.Object)
                return msg.GetRawText();

            if (TryBuildFromWeeBotShape(root, out var weebot))
                return weebot;

            if (root.TryGetProperty("fromUserName", out _) ||
                root.TryGetProperty("msgType", out _) ||
                root.TryGetProperty("content", out _))
                return raw;
        }
        catch
        {
            // not json
        }

        return raw.StartsWith('{') || raw.StartsWith('[') ? raw : null;
    }

    private static bool TryBuildFromWeeBotShape(JsonElement root, out string? json)
    {
        json = null;
        var roomId = ReadString(root, "roomId") ?? ReadString(root, "room_id");
        var text = ReadString(root, "text") ?? ReadString(root, "content");
        if (string.IsNullOrEmpty(text))
            return false;

        var chatId = roomId ?? ReadString(root, "talkerId") ?? ReadString(root, "from");
        if (string.IsNullOrEmpty(chatId))
            return false;

        var payload = new Dictionary<string, object?>
        {
            ["msgType"] = root.TryGetProperty("type", out var t) && t.TryGetInt32(out var ti) ? ti.ToString() : "1",
            ["fromUserName"] = new Dictionary<string, string?> { ["String"] = chatId },
            ["real_content"] = text,
            ["sender_nick"] = ReadString(root, "nickname") ?? ReadString(root, "sender_nick"),
            ["newMsgId"] = ReadString(root, "id") ?? Guid.NewGuid().ToString("N")
        };
        json = JsonSerializer.Serialize(payload);
        return true;
    }

    private static string? ReadString(JsonElement root, string name) =>
        root.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null;
}
