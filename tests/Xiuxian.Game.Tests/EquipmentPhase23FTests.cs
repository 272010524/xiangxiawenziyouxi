using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Equipment;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class EquipmentPhase23FTests : IAsyncLifetime
{
    private GameConfigStore _config = null!;

    public async Task InitializeAsync()
    {
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public void SetReforge_ConfigActive()
    {
        Assert.True(_config.IsEquipmentSetReforgeActive);
    }

    [Fact]
    public void ApplySet_RewritesNameTag()
    {
        var set = _config.ArtifactSetEffects.Sets.First(s => s.Key == "baojun");
        var entry = new EquipEntry
        {
            Name = "天尊仙器『游龙』剑",
            SetKey = "youlong",
            SetName = "游龙"
        };
        EquipmentSetReforgeHelper.ApplySet(entry, set);
        Assert.Equal("baojun", entry.SetKey);
        Assert.Contains("暴君", entry.Name);
        Assert.DoesNotContain("游龙", entry.Name);
    }

    [Fact]
    public void Potential_OnEquipAndUnequip()
    {
        var p = new PlayerEntity { WxId = "test", UnallocatedPotential = 10, PotStrength = 5 };
        var entry = new EquipEntry
        {
            Affixes = [new EquipAffixLine { Key = EquipmentAffixCatalog.AllPotential, Value = 40 }]
        };
        EquipmentPotentialHelper.OnEquip(p, entry);
        Assert.Equal(50, p.UnallocatedPotential);
        EquipmentPotentialHelper.OnUnequip(p, entry);
        Assert.Equal(10, p.UnallocatedPotential);
        Assert.Equal(5, p.PotStrength);
    }

    [Fact]
    public void Potential_Unequip_DeductsAllocatedFirst()
    {
        var p = new PlayerEntity { WxId = "test", UnallocatedPotential = 5, PotStrength = 20, PotAgility = 10 };
        EquipmentPotentialHelper.RemovePotentialGrant(p, 40);
        Assert.Equal(0, p.UnallocatedPotential);
        Assert.Equal(0, p.PotStrength);
        Assert.Equal(0, p.PotAgility);
    }

    [Fact]
    public void ForgeSuccess_CapsAt75WithBonuses()
    {
        var p = new PlayerEntity { WxId = "test", ForgeLevel = 100, InventoryJson = "{\"tianjie_forge_ding\":1}" };
        var rate = EquipmentForgeSuccessCalculator.CalcArtifactForgeSuccessPercent(p, _config);
        Assert.Equal(75, rate);
    }

    [Fact]
    public void ValidateSetReforge_RequiresEquipped()
    {
        var entry = new EquipEntry
        {
            Id = 1,
            IsArtifact = true,
            Grade = "SSS",
            SetName = "暴君",
            SetKey = "baojun"
        };
        var data = new ZhengfaEquipmentData();
        var (ok, err) = EquipmentSetReforgeHelper.ValidateTarget(entry, data, _config.EquipmentSetReforgeRules);
        Assert.False(ok);
        Assert.Contains("穿戴", err);
    }
}
