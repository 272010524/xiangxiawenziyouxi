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

    /// <summary>开战时刻序列：每日开放后首场 10:15，此后每 15 分钟一场。</summary>
    public static IEnumerable<DateTime> SlotStartsOnDate(DateTime localDate, BattlefieldScheduleConfig cfg)
    {
        var firstOffset = cfg.FirstBattleMinutesAfterOpen > 0
            ? cfg.FirstBattleMinutesAfterOpen
            : cfg.SlotIntervalMinutes;
        var first = localDate.Date.AddHours(cfg.DailyOpenHour).AddMinutes(firstOffset);
        var lastStart = localDate.Date.AddHours(cfg.DailyCloseHour);
        for (var t = first; t <= lastStart; t = t.AddMinutes(cfg.SlotIntervalMinutes))
            yield return t;
    }

    public static BattlefieldSlotInfo BuildSlot(DateTime slotStartLocal, BattlefieldScheduleConfig cfg, TimeZoneInfo tz)
    {
        var startUtc = ToUtc(slotStartLocal, tz);
        var lockLocal = slotStartLocal.AddMinutes(-cfg.LockBeforeStartMinutes);
        var regEndLocal = lockLocal.AddMinutes(1).AddSeconds(-1);
        var regStartLocal = slotStartLocal.AddMinutes(-cfg.RegistrationMinutesBeforeStart);
        var key = slotStartLocal.ToString("yyyy-MM-dd'T'HH:mm");
        return new BattlefieldSlotInfo(
            key,
            startUtc,
            ToUtc(regStartLocal, tz),
            ToUtc(regEndLocal, tz),
            ToUtc(slotStartLocal.AddMinutes(-cfg.LockBeforeStartMinutes), tz),
            ToUtc(slotStartLocal.AddMinutes(-cfg.OwnTeamVisibleBeforeStartMinutes), tz),
            ToUtc(slotStartLocal.AddMinutes(-cfg.EnemyTeamVisibleBeforeStartMinutes), tz),
            ToUtc(slotStartLocal.AddMinutes(-cfg.MoveBeforeStartMinutes), tz));
    }

    public static IReadOnlyList<BattlefieldSlotInfo> BuildDailySlots(
        DateTime localDate,
        BattlefieldScheduleConfig cfg,
        TimeZoneInfo tz)
    {
        var openLocal = localDate.Date.AddHours(cfg.DailyOpenHour);
        var openUtc = ToUtc(openLocal, tz);
        var list = SlotStartsOnDate(localDate, cfg).Select(s => BuildSlot(s, cfg, tz)).ToList();
        for (var i = 0; i < list.Count; i++)
        {
            var regStartUtc = i == 0 ? openUtc : list[i - 1].RegistrationEndUtc.AddTicks(1);
            var slot = list[i];
            list[i] = slot with { RegistrationStartUtc = regStartUtc };
        }
        return list;
    }

    /// <summary>分配报名场次：链式报名窗，无空隙；取消后重匹配仍进当前窗对应场次。</summary>
    public static BattlefieldSlotInfo? ResolveRegistrationSlot(DateTimeOffset utcNow, BattlefieldScheduleConfig cfg, TimeZoneInfo tz)
    {
        var local = ToLocal(utcNow, tz);
        if (!IsDailyOpenWindow(utcNow, cfg, tz))
            return null;

        var slots = BuildDailySlots(local.Date, cfg, tz);
        if (slots.Count == 0) return null;

        foreach (var slot in slots)
        {
            if (utcNow >= slot.RegistrationStartUtc && utcNow <= slot.RegistrationEndUtc)
                return slot;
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
