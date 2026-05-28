using Xiuxian.Game.Abstractions.Logging;

namespace Xiuxian.Infrastructure.Logging;

/// <summary>界面日志格式化与截断（完整内容写入文件日志）。</summary>
public static class LogDisplayHelper
{
    public const int MaxUiMessageChars = 360;
    /// <summary>Hook 入站/出站时在界面追加 JSON 正文（字节数见 WeChat HookTrafficLogger）。</summary>
    public const int MaxHookUiDetailChars = 8000;

    public static string FormatForUi(LogEntry entry)
    {
        var msg = Truncate(entry.Message, MaxUiMessageChars);
        var line = $"[{entry.Timestamp.ToLocalTime():HH:mm:ss.fff}] [{entry.Category}] {entry.Level} | {msg}";
        var detailLimit = entry.Category is LogCategory.HookRecv or LogCategory.HookSend
            ? MaxHookUiDetailChars
            : 0;
        if (detailLimit > 0 && !string.IsNullOrEmpty(entry.Detail))
            line += Environment.NewLine + Truncate(entry.Detail, detailLimit);
        return line;
    }

    public static string Truncate(string? text, int max)
    {
        if (string.IsNullOrEmpty(text)) return "";
        text = text.Replace('\r', ' ').Replace('\n', ' ');
        return text.Length <= max ? text : text[..max] + "…";
    }
}
