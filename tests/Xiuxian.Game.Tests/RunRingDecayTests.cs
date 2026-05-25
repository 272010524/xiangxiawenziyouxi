using System.Text.Json;
using Xunit;
using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Tests;

public sealed class RunRingDecayTests
{
    [Fact]
    public void RunRing_RewardDecay_MatchesDesign_100_50_20()
    {
        var path = Path.Combine(RepoPaths.FindGameConfigDir(), "run_ring.json");
        var cfg = JsonSerializer.Deserialize<RunRingConfigFile>(File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        Assert.NotNull(cfg);
        Assert.Equal(3, cfg!.WeeklyMaxRuns);
        Assert.Equal(100, cfg.RingsPerRun);
        Assert.Equal([1.0, 0.5, 0.2], cfg.RewardDecay);
    }
}
