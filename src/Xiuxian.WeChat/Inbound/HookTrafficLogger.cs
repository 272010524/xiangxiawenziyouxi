using Microsoft.Extensions.Logging;
using Serilog.Context;
using SerilogLog = Serilog.Log;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Logging;
using Xiuxian.WeChat.Parsing;

namespace Xiuxian.WeChat.Inbound;

/// <summary>
/// Records Hook traffic. The UI receives a short summary only; full payloads go to the rolling Hook log.
/// </summary>
public sealed class HookTrafficLogger(
    ILogBroadcaster logBroadcaster,
    ILogger<HookTrafficLogger> logger)
{
    public const int MaxUiDetailChars = 8000;
    public const int MaxFileBodyChars = 512_000;

    public void LogInbound(string raw, string channel, string? detailPath)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return;

        var pathSuffix = string.IsNullOrEmpty(detailPath) ? "" : $" {detailPath}";
        var summary = HookMessageParser.DescribeForLog(raw);
        var headline = $"IN {channel}{pathSuffix} | {raw.Length}B | {summary}";

        logBroadcaster.Publish(new LogEntry(
            DateTimeOffset.UtcNow,
            LogCategory.HookRecv,
            "INFO",
            headline,
            LogDisplayHelper.Truncate(raw, MaxUiDetailChars)));

        WriteSerilog(nameof(LogCategory.HookRecv), channel, detailPath, raw, headline);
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
            WriteSerilog(nameof(LogCategory.HookSend), "OUT", null, body, headline);
    }

    private static void WriteSerilog(string categoryName, string channel, string? path, string raw, string headline)
    {
        var fileBody = LogDisplayHelper.Truncate(raw, MaxFileBodyChars);
        using (LogContext.PushProperty("Category", categoryName))
        {
            SerilogLog.Information(
                "{Headline}\n--- Hook body ({Channel}{Path}) ---\n{HookBody}",
                headline,
                channel,
                path ?? "",
                fileBody);
        }
    }
}
