using System.Text.Json;
using Xunit;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.RunRing;

namespace Xiuxian.Game.Tests;

public sealed class RunRingTaskPickerTests
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    [Fact]
    public void Pick_Level91_FavorsExploreOverFree()
    {
        var cfg = LoadRunRing();
        var pool = new List<RunRingTaskDef>
        {
            new() { Type = "explore_once", Desc = "探索" },
            new() { Type = "free", Desc = "拜访" }
        };

        var explore = 0;
        for (var i = 0; i < 500; i++)
        {
            if (RunRingTaskPicker.Pick(pool, 95, cfg).Type == "explore_once")
                explore++;
        }

        Assert.True(explore > 300, $"探索权重应显著高于 free，实际 explore={explore}/500");
    }

    [Fact]
    public void RunRing_Config_HasLevel91WeightTier()
    {
        var cfg = LoadRunRing();
        var tier = cfg.LevelWeightTiers.FirstOrDefault(t => t.MinPlayerLevel == 91);
        Assert.NotNull(tier);
        Assert.True(tier!.TypeWeights.GetValueOrDefault("explore_once") >= 3);
        Assert.True(tier.TypeWeights.GetValueOrDefault("map_taofa") >= 2);
    }

    private static RunRingConfigFile LoadRunRing()
    {
        var path = Path.Combine(RepoPaths.FindGameConfigDir(), "run_ring.json");
        return JsonSerializer.Deserialize<RunRingConfigFile>(File.ReadAllText(path), JsonOptions)!;
    }
}
