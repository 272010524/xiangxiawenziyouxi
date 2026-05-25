using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.Hosted;

/// <summary>北京时间定时条目是否应在当前分钟触发（纯函数，可单测）。</summary>
public static class ScheduleTickEvaluator
{
    public static bool ShouldFire(
        int dayOfWeek,
        int hour,
        int minute,
        bool oncePerDay,
        string scheduleKey,
        DateTime cnNow,
        string todayDate,
        IReadOnlyDictionary<string, string> lastFiredByKey)
    {
        if (dayOfWeek >= 0 && (int)cnNow.DayOfWeek != dayOfWeek)
            return false;
        if (cnNow.Hour != hour || cnNow.Minute != minute)
            return false;
        if (oncePerDay && lastFiredByKey.TryGetValue(scheduleKey, out var last) && last == todayDate)
            return false;
        return true;
    }

    public static string ResolveKey(ActivityBroadcastDef entry) =>
        string.IsNullOrWhiteSpace(entry.Key)
            ? $"{entry.Hour}:{entry.Minute}:{entry.Message.GetHashCode()}"
            : entry.Key;

    public static string ResolveDailyReminderKey(DailyReminderScheduleDef def) =>
        string.IsNullOrWhiteSpace(def.Key) ? "daily_reminder" : def.Key;
}
