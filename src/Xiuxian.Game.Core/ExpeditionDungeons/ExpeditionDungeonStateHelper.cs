using System.Text.Json;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.ExpeditionDungeons;

/// <summary>征伐副本玩家进度 JSON（与 <see cref="ExpeditionDungeonService"/> 同结构）。</summary>
internal static class ExpeditionDungeonStateHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    internal static ExpeditionDungeonPlayerState Load(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.ExpeditionDungeonJson)) return new ExpeditionDungeonPlayerState();
        try
        {
            return JsonSerializer.Deserialize<ExpeditionDungeonPlayerState>(p.ExpeditionDungeonJson, JsonOpts)
                ?? new ExpeditionDungeonPlayerState();
        }
        catch { return new ExpeditionDungeonPlayerState(); }
    }

    internal static void Save(PlayerEntity p, ExpeditionDungeonPlayerState s) =>
        p.ExpeditionDungeonJson = JsonSerializer.Serialize(s, JsonOpts);

    internal static bool EnsureWeekly(ExpeditionDungeonPlayerState state)
    {
        var week = WeekKey();
        if (string.Equals(state.Week, week, StringComparison.Ordinal)) return false;
        state.Week = week;
        state.Normal = new ExpeditionTierState();
        state.Hard = new ExpeditionTierState();
        return true;
    }

    internal static ExpeditionTierState GetTier(ExpeditionDungeonPlayerState state, bool hard) =>
        hard ? state.Hard : state.Normal;

    internal static ExpeditionDungeonProgress GetProgress(ExpeditionTierState tier, int dungeonId)
    {
        if (!tier.Dungeons.TryGetValue(dungeonId, out var prog))
        {
            prog = new ExpeditionDungeonProgress();
            tier.Dungeons[dungeonId] = prog;
        }
        return prog;
    }

    private static string WeekKey()
    {
        var bj = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8)).DateTime;
        return $"{bj:yyyy}-W{System.Globalization.ISOWeek.GetWeekOfYear(bj):D2}";
    }

    internal sealed class ExpeditionDungeonPlayerState
    {
        public string Week { get; set; } = "";
        public ExpeditionTierState Normal { get; set; } = new();
        public ExpeditionTierState Hard { get; set; } = new();
    }

    internal sealed class ExpeditionTierState
    {
        public int WeeklyRunsUsed { get; set; }
        public int BonusWeeklyRuns { get; set; }
        public Dictionary<int, ExpeditionDungeonProgress> Dungeons { get; set; } = new();
        public ExpeditionActiveRun? Active { get; set; }
        public long LastVictoryAtUnix { get; set; }
    }

    internal sealed class ExpeditionDungeonProgress
    {
        public int RunsThisWeek { get; set; }
        public long CooldownUntilUnix { get; set; }
    }

    internal sealed class ExpeditionActiveRun
    {
        public int DungeonId { get; set; }
        public long BossPower { get; set; }
        public long FightStartedAtUnix { get; set; }
    }
}
