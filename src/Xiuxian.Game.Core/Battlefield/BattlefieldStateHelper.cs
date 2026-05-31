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

    public static void EnsureDefaults(PlayerEntity p)
    {
        if (p.BattlefieldRankId < 1) p.BattlefieldRankId = 1;
        if (p.BattlefieldStage < 1) p.BattlefieldStage = 1;
        if (p.BattlefieldStars < 1) p.BattlefieldStars = 1;
    }
}
