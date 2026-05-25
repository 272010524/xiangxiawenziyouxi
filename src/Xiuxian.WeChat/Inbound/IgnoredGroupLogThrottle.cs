using System.Collections.Concurrent;

namespace Xiuxian.WeChat.Inbound;

internal static class IgnoredGroupLogThrottle
{
    private static readonly ConcurrentDictionary<string, DateTimeOffset> LastLogged = new(StringComparer.OrdinalIgnoreCase);
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    public static bool ShouldLog(string chatId)
    {
        var now = DateTimeOffset.UtcNow;
        if (LastLogged.TryGetValue(chatId, out var last) && now - last < Interval)
            return false;
        LastLogged[chatId] = now;
        return true;
    }
}
