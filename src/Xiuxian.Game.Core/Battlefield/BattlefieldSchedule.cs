using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.Battlefield;

public sealed record BattlefieldSlotInfo(
    string SlotKey,
    DateTimeOffset StartUtc,
    DateTimeOffset RegistrationStartUtc,
    DateTimeOffset RegistrationEndUtc,
    DateTimeOffset LockUtc,
    DateTimeOffset OwnTeamVisibleUtc,
    DateTimeOffset EnemyTeamVisibleUtc,
    DateTimeOffset MovePhaseUtc);

public static class BattlefieldSchedule
{
    public static TimeZoneInfo ResolveTimeZone(BattlefieldScheduleConfig cfg)
    {
        foreach (var id in new[] { cfg.TimeZoneId, "China Standard Time", "Asia/Shanghai" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch { /* try next */ }
        }
        return TimeZoneInfo.CreateCustomTimeZone("CST+8", TimeSpan.FromHours(8), "China", "China");
    }

    public static DateTimeOffset ToUtc(DateTime local, TimeZoneInfo tz) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), tz);

    public static DateTime ToLocal(DateTimeOffset utc, TimeZoneInfo tz) =>
        TimeZoneInfo.ConvertTimeFromUtc(utc.UtcDateTime, tz);

    public static bool IsDailyOpenWindow(DateTimeOffset utcNow, BattlefieldScheduleConfig cfg, TimeZoneInfo tz)
    {
        var local = ToLocal(utcNow, tz);
        var h = local.Hour + local.Minute / 60.0;
        return h >= cfg.DailyOpenHour && h < cfg.DailyCloseHour;
    }

    public static IEnumerable<DateTime> SlotStartsOnDate(DateTime localDate, BattlefieldScheduleConfig cfg)
    {
        var first = localDate.Date.AddHours(cfg.DailyOpenHour).AddMinutes(cfg.SlotIntervalMinutes);
        var lastStart = localDate.Date.AddHours(cfg.DailyCloseHour);
        for (var t = first; t <= lastStart; t = t.AddMinutes(cfg.SlotIntervalMinutes))
            yield return t;
    }

    public static BattlefieldSlotInfo BuildSlot(DateTime slotStartLocal, BattlefieldScheduleConfig cfg, TimeZoneInfo tz)
    {
        var startUtc = ToUtc(slotStartLocal, tz);
        var regStart = slotStartLocal.AddMinutes(-cfg.RegistrationMinutesBeforeStart);
        var regEnd = slotStartLocal.AddMinutes(-cfg.RegistrationCloseMinutesBeforeStart);
        var key = slotStartLocal.ToString("yyyy-MM-dd'T'HH:mm");
        return new BattlefieldSlotInfo(
            key,
            startUtc,
            ToUtc(regStart, tz),
            ToUtc(regEnd, tz),
            ToUtc(slotStartLocal.AddMinutes(-cfg.LockBeforeStartMinutes), tz),
            ToUtc(slotStartLocal.AddMinutes(-cfg.OwnTeamVisibleBeforeStartMinutes), tz),
            ToUtc(slotStartLocal.AddMinutes(-cfg.EnemyTeamVisibleBeforeStartMinutes), tz),
            ToUtc(slotStartLocal.AddMinutes(-cfg.MoveBeforeStartMinutes), tz));
    }

    /// <summary>分配报名场次：在报名窗内为当前场；超过报名截止则下一场。</summary>
    public static BattlefieldSlotInfo? ResolveRegistrationSlot(DateTimeOffset utcNow, BattlefieldScheduleConfig cfg, TimeZoneInfo tz)
    {
        var local = ToLocal(utcNow, tz);
        if (!IsDailyOpenWindow(utcNow, cfg, tz))
            return null;

        foreach (var start in SlotStartsOnDate(local.Date, cfg))
        {
            var slot = BuildSlot(start, cfg, tz);
            if (utcNow >= slot.RegistrationStartUtc && utcNow <= slot.RegistrationEndUtc)
                return slot;
        }

        foreach (var start in SlotStartsOnDate(local.Date, cfg))
        {
            var slot = BuildSlot(start, cfg, tz);
            if (utcNow > slot.RegistrationEndUtc && utcNow < slot.StartUtc)
            {
                var next = start.AddMinutes(cfg.SlotIntervalMinutes);
                if (next.TimeOfDay.TotalHours >= cfg.DailyCloseHour)
                    return null;
                return BuildSlot(next, cfg, tz);
            }
        }

        return null;
    }

    public static BattlefieldSlotInfo? FindSlotByKey(string slotKey, DateTimeOffset utcNow, BattlefieldScheduleConfig cfg, TimeZoneInfo tz)
    {
        if (!DateTime.TryParse(slotKey, out var localStart))
            return null;
        return BuildSlot(localStart, cfg, tz);
    }

    public static bool IsLocked(DateTimeOffset utcNow, BattlefieldSlotInfo slot) =>
        utcNow >= slot.LockUtc && utcNow < slot.StartUtc;

    public static bool CanCancelMatch(DateTimeOffset utcNow, BattlefieldSlotInfo slot) =>
        utcNow < slot.LockUtc;

    public static bool CanViewOwnTeam(DateTimeOffset utcNow, BattlefieldSlotInfo slot) =>
        utcNow >= slot.OwnTeamVisibleUtc && utcNow < slot.StartUtc;

    public static bool CanViewEnemyTeam(DateTimeOffset utcNow, BattlefieldSlotInfo slot) =>
        utcNow >= slot.EnemyTeamVisibleUtc && utcNow < slot.StartUtc;

    public static bool CanMoveBeforeStart(DateTimeOffset utcNow, BattlefieldSlotInfo slot) =>
        utcNow >= slot.MovePhaseUtc && utcNow < slot.StartUtc;

    public static int SecondsUntilMoveWindow(DateTimeOffset utcNow, BattlefieldSlotInfo slot)
    {
        if (utcNow >= slot.MovePhaseUtc) return 0;
        return Math.Max(0, (int)Math.Ceiling((slot.MovePhaseUtc - utcNow).TotalSeconds));
    }

    public static string FormatLocalTime(DateTimeOffset utc, TimeZoneInfo tz)
    {
        var local = ToLocal(utc, tz);
        return local.ToString("HH:mm");
    }
}
