using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Serilog.Context;
using SerilogLog = Serilog.Log;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Configuration;
using Xiuxian.Infrastructure.Logging;
using Xiuxian.WeChat.Parsing;

namespace Xiuxian.WeChat.Inbound;

/// <summary>
/// Hook 文件日志 + 出站 UI 摘要。入站 UI 摘要由 <see cref="HookInboundProcessor"/> 统一输出；完整 payload 见 hook-*.log。
/// </summary>
public sealed class HookTrafficLogger(
    ILogBroadcaster logBroadcaster,
    IOptions<HookOptions> hookOptions,
    ILogger<HookTrafficLogger> logger)
{
    public const int MaxFileBodyChars = 512_000;

    public void LogInbound(string raw, string channel, string? detailPath)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return;

        var pathSuffix = string.IsNullOrEmpty(detailPath) ? "" : $" {detailPath}";
        var summary = HookMessageParser.DescribeForLog(raw);
        var headline = BuildInboundHeadline(channel, pathSuffix, raw.Length, summary);

        WriteFileLog(nameof(LogCategory.HookRecv), channel, detailPath, raw, headline);
        logger.LogDebug("Hook inbound {Channel}{Path} {Bytes}B", channel, detailPath, raw.Length);
    }

    public void LogOutbound(string headline, string? body, string level = "INFO")
    {
        logBroadcaster.Publish(new LogEntry(
            DateTimeOffset.UtcNow,
            LogCategory.HookSend,
            level,
            headline));

        if (!string.IsNullOrEmpty(body))
            WriteFileLog(nameof(LogCategory.HookSend), "OUT", null, body, headline);
    }

    private static string BuildInboundHeadline(string channel, string pathSuffix, int bytes, string contentSummary) =>
        $"微信消息 | 来源:{channel}{pathSuffix} | {bytes}B | 内容摘要:{LogDisplayHelper.Truncate(contentSummary, 280)}";

    private void WriteFileLog(string categoryName, string channel, string? path, string raw, string headline)
    {
        using (LogContext.PushProperty("Category", categoryName))
        {
            if (hookOptions.Value.LogRawPayload)
            {
                var fileBody = LogDisplayHelper.Truncate(raw, MaxFileBodyChars);
                SerilogLog.Information(
                    "{Headline}\n--- Hook body ({Channel}{Path}) ---\n{HookBody}",
                    headline,
                    channel,
                    path ?? "",
                    fileBody);
            }
            else
            {
                SerilogLog.Information(
                    "{Headline} | 文件摘要模式（完整 payload 需 Hook:LogRawPayload=true）",
                    headline);
            }
        }
    }
}
