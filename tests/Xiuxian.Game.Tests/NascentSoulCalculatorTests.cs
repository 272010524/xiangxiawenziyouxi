using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.NascentSoul;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class NascentSoulCalculatorTests
{
    [Fact]
    public void SpiritMarrowCost_Level20_Is40_And21_Is44()
    {
        var cfg = new NascentSpiritMarrowCostConfig { Tier1Base = 10 };
        Assert.Equal(40, NascentSoulCalculator.SpiritMarrowCostForLevel(20, cfg));
        Assert.Equal(44, NascentSoulCalculator.SpiritMarrowCostForLevel(21, cfg));
    }

    [Fact]
    public void RollTier_RespectsSpecialCount()
    {
        var rules = new NascentSoulConfigFile
        {
            AptitudeElements = ["雷"],
            SpecialStatKinds = ["生命"],
            RealmTiers =
            [
                new() { Tier = 5, CapAptitude = 17, CapDivineSense = 9, CapLife = 15, CapAttack = 6.5, CapDefense = 6.5, SpecialCount = 2 },
            ],
        };
        var roll = NascentSoulCalculator.RollTier(rules.RealmTiers[0], rules, Random.Shared);
        Assert.Equal(2, roll.Specials.Count);
        Assert.True(roll.Aptitude <= 17);
    }

    [Fact]
    public void Compute_SumsTierStatsByLevel()
    {
        var state = new NascentSoulState
        {
            Level = 2,
            Tiers =
            [
                new() { Tier = 1, DivineSense = 3, Life = 10, Attack = 2, Defense = 2 },
                new() { Tier = 2, DivineSense = 4, Life = 5, Attack = 4, Defense = 4 },
            ],
        };
        var stats = NascentSoulCalculator.Compute(state);
        Assert.Equal((3 + 4) * 2, stats.DivineSense);
        Assert.Equal((10 + 5) * 2, stats.Life);
    }
}
