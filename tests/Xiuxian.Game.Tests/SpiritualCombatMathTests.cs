using Xiuxian.Game.Content;
using Xiuxian.Game.Core.SpiritualRoot;
using Xiuxian.Infrastructure.Paths;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class SpiritualCombatMathTests : IAsyncLifetime
{
    private GameConfigStore _config = null!;

    public async Task InitializeAsync()
    {
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public void Proficiency_MaxLevel10_Gives10Percent()
    {
        Assert.Equal(10, SpiritualCombatMath.ProficiencyBonusPercent(_config, 10));
        Assert.Equal(1, SpiritualCombatMath.ProficiencyBonusPercent(_config, 1));
    }

    [Fact]
    public void Aptitude_100Points_Gives10Percent()
    {
        Assert.Equal(10, SpiritualCombatMath.AptitudeBonusPercent(_config, 100));
        Assert.Equal(1, SpiritualCombatMath.AptitudeBonusPercent(_config, 10));
    }

    [Fact]
    public void Restraint_FiveElementThenVariant_StacksOnDamage()
    {
        var baseDmg = 10_000L;
        var afterFe = SpiritualCombatMath.ApplyRestraintLayers(
            baseDmg, _config, "wood", "earth", isSkill: true);
        Assert.Equal(13_000, afterFe);
        var afterVa = SpiritualCombatMath.ApplyRestraintLayers(
            afterFe, _config, "thunder", "dark", isSkill: true);
        Assert.Equal(14_300, afterVa);
    }

    [Fact]
    public void SpiritCost_MatchesCustomerTable()
    {
        Assert.Equal(500, SpiritualCombatMath.ResolveSpiritCost(_config, SpiritualCombatCostKeys.ElementBaseSkill));
        Assert.Equal(800, SpiritualCombatMath.ResolveSpiritCost(_config, SpiritualCombatCostKeys.VariantPrimarySkill));
        Assert.Equal(1200, SpiritualCombatMath.ResolveSpiritCost(_config, SpiritualCombatCostKeys.DivineLowTier));
        Assert.Equal(1500, SpiritualCombatMath.ResolveSpiritCost(_config, SpiritualCombatCostKeys.DivineMidTier));
        Assert.Equal(2000, SpiritualCombatMath.ResolveSpiritCost(_config, SpiritualCombatCostKeys.DivineHighTier));
    }
}
