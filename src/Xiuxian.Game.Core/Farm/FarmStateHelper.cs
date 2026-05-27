using System.Text.Json;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Farm;

internal sealed class FarmPlot
{
    public int Slot { get; set; }
    public string SeedKey { get; set; } = "";
    public DateTimeOffset PlantedAt { get; set; }
}

internal sealed class FarmPlayerState
{
    public int SchemaVersion { get; set; } = 2;
    public List<FarmPlot> Plots { get; set; } = [];
    public string? LastSeedClaimDay { get; set; }
    public Dictionary<string, int> RobbedPercentByDay { get; set; } = new();
    public Dictionary<string, long> LastRobbedByWxIdUnix { get; set; } = new();
    public Dictionary<string, long> LastFertilizedByWxIdUnix { get; set; } = new();
}

internal static class FarmStateHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static FarmPlayerState Load(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.FarmJson) || p.FarmJson == "{}")
            return new FarmPlayerState();
        try
        {
            var state = JsonSerializer.Deserialize<FarmPlayerState>(p.FarmJson, JsonOpts) ?? new();
            state.SchemaVersion = Math.Max(state.SchemaVersion, 2);
            return state;
        }
        catch { return new FarmPlayerState(); }
    }

    public static void Save(PlayerEntity p, FarmPlayerState s) =>
        p.FarmJson = JsonSerializer.Serialize(s, JsonOpts);

    public static int GetMaxPlots(PlayerEntity p, CaveGardenConfigFile cfg) =>
        Math.Min(cfg.MaxPlots, cfg.PlotsPerFarmLevel * p.FarmLevel);

    public static int GetGrowHours(PlayerEntity p, GardenSeedDef seed, CaveGardenConfigFile cfg)
    {
        var reduced = (p.FarmLevel - 1) * cfg.HoursReducedPerFarmLevel;
        var hours = seed.GrowHours > 0 ? seed.GrowHours : cfg.BaseGrowHours - reduced;
        return Math.Max(cfg.MinGrowHours, hours);
    }

    public static bool IsReady(FarmPlot plot, int growHours) =>
        DateTimeOffset.UtcNow >= plot.PlantedAt.AddHours(growHours);

    public static string TodayKey() => DateTime.UtcNow.AddHours(8).ToString("yyyy-MM-dd");
}
