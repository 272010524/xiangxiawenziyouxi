using System.Text.Json;
using Xiuxian.Game.Abstractions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Game.Abstractions.Pipeline;
using Xiuxian.Infrastructure.Bot;
using Xiuxian.Infrastructure.Configuration;
using Xiuxian.Infrastructure.Hosting;
using Xiuxian.Infrastructure.Logging;
using Xiuxian.WeChat.Parsing;

namespace Xiuxian.WeChat.Inbound;

public sealed class HookInboundProcessor(
    HookTrafficLogger trafficLogger,
    ILogBroadcaster logBroadcaster,
    ConnectionState connectionState,
    IMessagePipeline pipeline,
    IHookPipelineDiagnostics diagnostics,
    BotSettingsStore botSettings,
    IOptions<HookOptions> hookOptions)
{
    public async Task ProcessAsync(string raw, string channel, string? detailPath, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return;

        connectionState.NotifyCallbackReceived();

        var frames = HookPayloadNormalizer.ExtractMessageFrames(raw);
        if (frames.Count == 0)
            frames = [raw];

        foreach (var frame in frames)
        {
            if (string.IsNullOrWhiteSpace(frame))
                continue;

            diagnostics.Record(new HookPipelineEvent(DateTimeOffset.UtcNow, "inbound", "in", "received", channel, $"{detailPath ?? "/"} {frame.Length}B"));
            trafficLogger.LogInbound(frame, channel, detailPath);
            NoteSeenChatRoom(frame);

            var hookOpts = hookOptions.Value;
            var inbound = HookMessageParser.TryParse(frame, selfWxId: null);
            if (inbound is null)
            {
                diagnostics.Record(new HookPipelineEvent(DateTimeOffset.UtcNow, "parse", "in", "failed", channel, "message parse failed"));
                logBroadcaster.Publish(new LogEntry(
                    DateTimeOffset.UtcNow,
                    LogCategory.HookRecv,
                    "WARN",
                    $"{FormatReadableMessage(inbound: null, frame, channel)} | 状态:解析失败 | {HookMessageParser.DescribeForLog(frame)}",
                    null));
                continue;
            }

            if (HookSelfMessageFilter.ShouldDrop(frame, hookOpts, detailPath))
            {
                diagnostics.Record(new HookPipelineEvent(DateTimeOffset.UtcNow, "filter", "in", "dropped", channel, "self-message"));
                logBroadcaster.Publish(new LogEntry(
                    DateTimeOffset.UtcNow,
                    LogCategory.HookRecv,
                    "INFO",
                    $"{FormatReadableMessage(inbound, frame, channel)} | 状态:过滤(自身消息)",
                    null));
                continue;
            }

            var exempt = IsExemptCommand(inbound.Text);
            if (!exempt && !botSettings.IsGameChatAllowed(inbound.ChatId, inbound.IsGroup))
            {
                diagnostics.Record(new HookPipelineEvent(DateTimeOffset.UtcNow, "filter", "in", "dropped", channel, "chat not bound"));
                logBroadcaster.Publish(new LogEntry(
                    DateTimeOffset.UtcNow,
                    LogCategory.HookRecv,
                    "INFO",
                    $"{FormatReadableMessage(inbound, frame, channel)} | 状态:未绑定",
                    null));

                continue;
            }

            logBroadcaster.Publish(new LogEntry(
                DateTimeOffset.UtcNow,
                LogCategory.HookRecv,
                "INFO",
                $"{FormatReadableMessage(inbound, frame, channel)} | 状态:已派发",
                null));

            await pipeline.EnqueueAsync(inbound, cancellationToken);
            diagnostics.Record(new HookPipelineEvent(DateTimeOffset.UtcNow, "dispatch", "in", "success", channel, inbound.Text));
        }
    }

    private void NoteSeenChatRoom(string raw)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            var from = doc.RootElement.TryGetProperty("fromUserName", out var fu)
                ? fu.TryGetProperty("String", out var s) ? s.GetString() : fu.GetString()
                : null;
            if (string.IsNullOrEmpty(from) || !from.EndsWith("@chatroom", StringComparison.OrdinalIgnoreCase))
                return;

            var nick = doc.RootElement.TryGetProperty("member_info", out var mi) &&
                       mi.TryGetProperty("nickName", out var nn)
                ? nn.GetString()
                : null;
            botSettings.NoteSeenChatRoom(from, nick);
        }
        catch
        {
            // ignore malformed json for chatroom tracking
        }
    }

    private static string FormatReadableMessage(
        Xiuxian.Game.Abstractions.Messages.InboundMessage? inbound,
        string raw,
        string channel)
    {
        if (inbound is null)
            return $"微信消息 | 来源:{channel} | {raw.Length}B";

        var chatName = inbound.IsGroup ? TryReadChatRoomName(raw) : inbound.SenderNick;
        var chatDisplay = FormatNameWithId(chatName, inbound.ChatId);
        var senderDisplay = FormatNameWithId(inbound.SenderNick, inbound.SenderWxId);
        var text = LogDisplayHelper.Truncate(NormalizeInline(inbound.Text), 200);

        return inbound.IsGroup
            ? $"微信消息 | 来源:{channel} | 群:{chatDisplay} | 发送人:{senderDisplay} | 内容摘要:{text}"
            : $"微信消息 | 来源:{channel} | 私聊:{chatDisplay} | 发送人:{senderDisplay} | 内容摘要:{text}";
    }

    private static string FormatNameWithId(string? name, string id)
    {
        if (string.IsNullOrWhiteSpace(name) ||
            string.Equals(name.Trim(), id, StringComparison.OrdinalIgnoreCase))
            return id;

        return $"{NormalizeInline(name)}({id})";
    }

    private static string NormalizeInline(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "";

        return value.Replace("\r", " ").Replace("\n", " ").Trim();
    }

    private static string? TryReadChatRoomName(string raw)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            var root = doc.RootElement;
            return ReadNestedString(root, "sender_profile", "nickName")
                   ?? ReadNestedString(root, "fromUserProfile", "nickName")
                   ?? ReadNestedString(root, "chatroom_profile", "nickName")
                   ?? ReadString(root, "roomName")
                   ?? ReadString(root, "room_name")
                   ?? ReadString(root, "chatName")
                   ?? ReadString(root, "chat_name");
        }
        catch
        {
            return null;
        }
    }

    private static string? ReadNestedString(JsonElement root, string obj, string prop)
    {
        if (!root.TryGetProperty(obj, out var o))
            return null;

        if (!o.TryGetProperty(prop, out var p))
            return null;

        if (p.ValueKind == JsonValueKind.String)
            return p.GetString();

        if (p.TryGetProperty("String", out var s))
            return s.GetString();

        return null;
    }

    private static string? ReadString(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var p))
            return null;

        if (p.ValueKind == JsonValueKind.String)
            return p.GetString();

        if (p.TryGetProperty("String", out var s))
            return s.GetString();

        return null;
    }

    private static string FormatBoundGroups(BotSettingsStore botSettings)
    {
        var groups = botSettings.GetBoundChatRooms();
        if (groups.Count == 0) return "未设置";
        return string.Join(", ", groups.Select(g => g.Name));
    }

    private static bool IsExemptCommand(string text)
    {
        text = text.Trim();
        if (text.StartsWith('【') && text.Contains('】'))
        {
            var end = text.IndexOf('】');
            text = text[1..end];
        }

        var cmd = text.Split('#', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault() ?? "";
        return cmd is "绑定本群" or "切换绑定" or "迁移绑定" or "换绑群"
            or "ping" or "测试" or "连通" or "PING";
    }
}
