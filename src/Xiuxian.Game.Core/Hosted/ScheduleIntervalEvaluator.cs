namespace Xiuxian.Game.Core.Hosted;

public static class ScheduleIntervalEvaluator
{
    public static bool ShouldRun(
        int intervalMinutes,
        string kind,
        DateTimeOffset nowUtc,
        IReadOnlyDictionary<string, DateTimeOffset> lastByKind)
    {
        if (intervalMinutes <= 0 || string.IsNullOrWhiteSpace(kind))
            return false;
        if (!lastByKind.TryGetValue(kind, out var last))
            return true;
        return nowUtc - last >= TimeSpan.FromMinutes(intervalMinutes);
    }
}
