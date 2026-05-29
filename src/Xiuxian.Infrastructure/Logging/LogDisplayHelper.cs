using Xiuxian.Game.Abstractions.Logging;

namespace Xiuxian.Infrastructure.Logging;

/// <summary>界面日志格式化与截断（完整 Hook 原文仅进文件日志，见 Hook:LogRawPayload）。</summary>
public static class LogDisplayHelper
{
    public const int MaxUiMessageChars = 360;

    /// <summary>UI 禁止展示 Hook raw/Detail；完整报文见 data/ephemeral/logs/hook-*.log（需 Hook:LogRawPayload=true）。</summary>
    public const int MaxHookUiDetailChars = 0;

    public static string FormatForUi(LogEntry entry)
    {
        var msg = Truncate(entry.Message, MaxUiMessageChars);
        return $"[{entry.Timestamp.ToLocalTime():HH:mm:ss.fff}] [{entry.Category}] {entry.Level} | {msg}";
    }

    public static string Truncate(string? text, int max)
    {
        if (string.IsNullOrEmpty(text)) return "";
        text = text.Replace('\r', ' ').Replace('\n', ' ');
        return text.Length <= max ? text : text[..max] + "…";
    }
}
