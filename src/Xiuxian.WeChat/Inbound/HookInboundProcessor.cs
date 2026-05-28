using System.Text.Json;
using Xiuxian.Game.Abstractions.Logging;
using Microsoft.Extensions.Options;
using Xiuxian.Game.Abstractions.Pipeline;
using Xiuxian.Infrastructure.Bot;
using Xiuxian.Infrastructure.Configuration;
using Xiuxian.Infrastructure.Hosting;
using Xiuxian.WeChat.Parsing;

namespace Xiuxian.WeChat.Inbound;

public sealed class HookInboundProcessor(
    HookTrafficLogger trafficLogger,
    ILogBroadcaster logBroadcaster,
    ConnectionState connectionState,
    IMessagePipeline pipeline,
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

            logBroadcaster.Publish(new LogEntry(
                DateTimeOffset.UtcNow,
                LogCategory.HookRecv,
                "INFO",
                $"↑ {channel} {detailPath ?? "/"} | {frame.Length}B",
                null));
            trafficLogger.LogInbound(frame, channel, detailPath);
            NoteSeenChatRoom(frame);

            var hookOpts = hookOptions.Value;
            var inbound = HookMessageParser.TryParse(frame, selfWxId: null);
            if (inbound is null)
            {
                var preview = frame.Length > 140 ? $"{frame[..140]}..." : frame;
                logBroadcaster.Publish(new LogEntry(
                    DateTimeOffset.UtcNow,
                    LogCategory.HookRecv,
                    "WARN",
                    "回调已收到，但消息解析失败（可能是非聊天事件或格式变更）",
                    preview));
                continue;
            }

            logBroadcaster.Publish(new LogEntry(
                DateTimeOffset.UtcNow,
                LogCategory.HookRecv,
                "INFO",
                $"IN parsed | chat:{inbound.ChatId} | group:{inbound.IsGroup} | sender:{inbound.SenderWxId}",
                inbound.Text));

            if (HookSelfMessageFilter.ShouldDrop(frame, hookOpts, detailPath))
            {
                logBroadcaster.Publish(new LogEntry(
                    DateTimeOffset.UtcNow,
                    LogCategory.HookRecv,
                    "INFO",
                    $"IN recorded; not routed to game because it matches self-message filter | chat:{inbound.ChatId} | sender:{inbound.SenderWxId}",
                    inbound.Text));
                continue;
            }

            var exempt = IsExemptCommand(inbound.Text);
            if (!exempt && !botSettings.IsGameChatAllowed(inbound.ChatId, inbound.IsGroup))
            {
                logBroadcaster.Publish(new LogEntry(
                    DateTimeOffset.UtcNow,
                    LogCategory.HookRecv,
                    "INFO",
                    $"IN recorded; not routed to game because chat is not bound | chat:{inbound.ChatId} | sender:{inbound.SenderWxId}",
                    inbound.Text));

                continue;
            }

            await pipeline.EnqueueAsync(inbound, cancellationToken);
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
        return cmd is "绑定本群" or "切换绑定" or "迁移绑定" or "换绑群";
    }
}
