using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Equipment;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class EquipmentPhase23Tests : IAsyncLifetime
{
    private GameConfigStore _config = null!;

    public async Task InitializeAsync()
    {
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public void WashRefineEnchant_ConfigsActive()
    {
        Assert.True(_config.IsEquipmentWashActive);
        Assert.True(_config.IsEquipmentRefineRulesActive);
        Assert.True(_config.IsEquipmentEnchantActive);
        Assert.True(_config.IsEquipmentTransferActive);
    }

    [Fact]
    public void WashCost_IncreasesEveryTenWashes()
    {
        var e = new EquipEntry { WashCount = 0, RealmBand = "1", Name = "测试剑", Slot = "weapon" };
        var c0 = EquipmentStatRollEngine.ResolveWashCost(e, _config);
        e.WashCount = 10;
        var c10 = EquipmentStatRollEngine.ResolveWashCost(e, _config);
        Assert.True(c10 > c0);
    }

    [Fact]
    public void RollFull_ProducesGradeAndAffixes()
    {
        var band = _config.EquipmentRealms.RealmBands.First();
        var entry = new EquipEntry { Slot = "weapon", Name = "枪", RealmBand = band.Key };
        EquipmentStatRollEngine.RollFull(entry, _config, band, allowEx: false);
        Assert.False(string.IsNullOrEmpty(entry.Grade));
        Assert.True(entry.Affixes.Count >= 1);
    }
}
