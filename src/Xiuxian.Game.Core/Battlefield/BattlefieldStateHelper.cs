using System.Globalization;
using System.Text.Json;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Battlefield;

public sealed class BattlefieldAuxState
{
    public string? WeeklyClaimIsoWeek { get; set; }
    public string? SeasonClaimSeasonKey { get; set; }
    public List<BattlefieldRecordEntry> Records { get; set; } = [];
    public int WinMvpCount { get; set; }
    public int LoseMvpCount { get; set; }
    public int WinStreak { get; set; }
    public int LoseStreak { get; set; }
    public string? CompensationClaimDate { get; set; }
    public int AfkCount { get; set; }
    public DateTimeOffset? BannedUntil { get; set; }
    public string? QueuedSlotKey { get; set; }
    public string? TeamId { get; set; }
    public int TeamSlot { get; set; }
    public string? PendingInviteTeamId { get; set; }
    public int WeeklyEntriesUsed { get; set; }
    public string? WeeklyEntriesResetKey { get; set; }
    public bool EntryConsumed { get; set; }
    public string? ActiveCombatId { get; set; }
    public bool CombatLocked { get; set; }
    /// <summary>本次征伐战场匹配/组队/进场来源群（结算战报优先投递）。</summary>
    public string? BattlefieldChatId { get; set; }

    /// <summary>GM 测试：周奖励可重复领取（不绕过段位门槛）。</summary>
    public bool GmUnlimitedWeeklyReward { get; set; }

    /// <summary>GM 测试：赛季奖励可重复领取（不绕过段位门槛）。</summary>
    public bool GmUnlimitedSeasonReward { get; set; }
}

public sealed class BattlefieldRecordEntry
{
    public DateTimeOffset At { get; set; }
    public string Summary { get; set; } = "";
}

public static class BattlefieldStateHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static BattlefieldAuxState LoadAux(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.BattlefieldJson))
            return new BattlefieldAuxState();
        try
        {
            return JsonSerializer.Deserialize<BattlefieldAuxState>(p.BattlefieldJson, JsonOpts) ?? new();
        }
        catch
        {
            return new BattlefieldAuxState();
        }
    }

    public static void SaveAux(PlayerEntity p, BattlefieldAuxState aux) =>
        p.BattlefieldJson = JsonSerializer.Serialize(aux, JsonOpts);

    public static string IsoWeekKey() =>
        $"{ISOWeek.GetYear(DateTime.UtcNow)}-W{ISOWeek.GetWeekOfYear(DateTime.UtcNow):D2}";

    public static string TodayKey() => DateTime.UtcNow.ToString("yyyy-MM-dd");

    public static string MondayWeekKey(DateTimeOffset utcNow)
    {
        var local = utcNow.ToOffset(TimeSpan.FromHours(8));
        var day = local.Date;
        var diff = ((int)day.DayOfWeek + 6) % 7;
        var monday = day.AddDays(-diff);
        return monday.ToString("yyyy-MM-dd");
    }

    public static void EnsureWeeklyEntries(BattlefieldAuxState aux, DateTimeOffset utcNow, int weeklyLimit)
    {
        var key = MondayWeekKey(utcNow);
        if (!string.Equals(aux.WeeklyEntriesResetKey, key, StringComparison.Ordinal))
        {
            aux.WeeklyEntriesResetKey = key;
            aux.WeeklyEntriesUsed = 0;
            aux.EntryConsumed = false;
        }
    }

    public static int WeeklyRemaining(BattlefieldAuxState aux, int weeklyLimit) =>
        Math.Max(0, weeklyLimit - aux.WeeklyEntriesUsed);

    public static bool IsMatchActive(BattlefieldAuxState aux) =>
        !string.IsNullOrEmpty(aux.QueuedSlotKey) || !string.IsNullOrEmpty(aux.TeamId);

    public static void EnsureDefaults(PlayerEntity p)
    {
        if (p.BattlefieldRankId < 1) p.BattlefieldRankId = 1;
        if (p.BattlefieldStage < 1) p.BattlefieldStage = 1;
        if (p.BattlefieldStars < 1) p.BattlefieldStars = 1;
    }
}
