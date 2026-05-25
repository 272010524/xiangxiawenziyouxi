using System.Text;
using Microsoft.Extensions.Logging;
using Serilog.Context;
using SerilogLog = Serilog.Log;
using Xiuxian.Game.Abstractions.Logging;
using Xiuxian.Infrastructure.Logging;
using Xiuxian.Infrastructure.Paths;
using Xiuxian.WeChat.Parsing;

namespace Xiuxian.WeChat.Inbound;

/// <summary>
/// 记录 Hook 入站/出站全部报文：界面摘要 + Detail 正文 + hook-YYYYMMDD.log 文件。
/// </summary>
public sealed class HookTrafficLogger(
    ILogBroadcaster logBroadcaster,
    DataPaths dataPaths,
    ILogger<HookTrafficLogger> logger)
{
    public const int MaxUiDetailChars = 8192;
    public const int MaxFileBodyChars = 512_000;

    public void LogInbound(string raw, string channel, string? detailPath)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return;

        var pathSuffix = string.IsNullOrEmpty(detailPath) ? "" : $" {detailPath}";
        var summary = HookMessageParser.DescribeForLog(raw);
        var headline = $"◀ {channel}{pathSuffix} | {raw.Length}B | {summary}";
        var uiDetail = LogDisplayHelper.Truncate(raw, MaxUiDetailChars);

        logBroadcaster.Publish(new LogEntry(
            DateTimeOffset.UtcNow,
            LogCategory.HookRecv,
            "INFO",
            headline,
            uiDetail));

        WriteSerilogAndFile(nameof(LogCategory.HookRecv), channel, detailPath, raw, headline);
        logger.LogInformation("Hook inbound {Channel}{Path} {Bytes}B", channel, detailPath, raw.Length);
    }

    public void LogOutbound(string headline, string? body, string level = "INFO")
    {
        var uiDetail = string.IsNullOrEmpty(body) ? null : LogDisplayHelper.Truncate(body, MaxUiDetailChars);

        logBroadcaster.Publish(new LogEntry(
            DateTimeOffset.UtcNow,
            LogCategory.HookSend,
            level,
            headline,
            uiDetail));

        if (!string.IsNullOrEmpty(body))
            WriteSerilogAndFile(nameof(LogCategory.HookSend), "OUT", null, body, headline);
    }

    private void WriteSerilogAndFile(string categoryName, string channel, string? path, string raw, string headline)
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

        AppendHookDailyFile(channel, path, fileBody);
    }

    private void AppendHookDailyFile(string channel, string? path, string body)
    {
        try
        {
            var fileName = $"hook-{DateTime.Now:yyyyMMdd}.log";
            if (!PathGuard.TryResolveUnder(dataPaths.LogsDir, fileName, out var fullPath, out _))
                return;

            var line = new StringBuilder()
                .Append('[').Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")).Append("] ")
                .Append(channel);
            if (!string.IsNullOrEmpty(path))
                line.Append(' ').Append(path);
            line.AppendLine();
            line.AppendLine(body);
            line.AppendLine("---");
            File.AppendAllText(fullPath, line.ToString(), Encoding.UTF8);
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "写入 hook 日志文件失败");
        }
    }
}
