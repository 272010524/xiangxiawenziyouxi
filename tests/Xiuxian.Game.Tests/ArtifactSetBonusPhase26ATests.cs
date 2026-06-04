using System.Text.Json;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Equipment;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class ArtifactSetBonusPhase26ATests : IAsyncLifetime
{
    private GameConfigStore _config = null!;

    public async Task InitializeAsync()
    {
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public void Config_IsActive_WithEightSets()
    {
        Assert.True(ArtifactSetBonusCalculator.IsActive(_config));
        Assert.Equal(8, _config.ArtifactSetEffects.Sets.Count);
    }

    [Fact]
    public void ApplyPercentBonuses_SixMeiying_AddsFivePctDodgeAndTenPctMain()
    {
        var pre = (Hp: 10_000L, Atk: 5000L, Def: 3000L, Hit: 1000L, Dodge: 2000L, Crit: 800L, Res: 600L);
        long hp = pre.Hp, atk = pre.Atk, def = pre.Def, hit = pre.Hit, dodge = pre.Dodge, crit = pre.Crit, res = pre.Res;
        var set = _config.ArtifactSetEffects.Sets.First(s => s.Key == "meiying");
        var bonus = new ArtifactSetBonusResult(set.DisplayName, 6, 10_000, "🆙", null);
        ArtifactSetBonusCalculator.ApplyPercentBonuses(
            ref hp, ref atk, ref def, ref hit, ref dodge, ref crit, ref res,
            pre, bonus, _config, []);
        Assert.Equal(2100, dodge);
        Assert.Equal(11_000, hp);
        Assert.Equal(5500, atk);
        Assert.Equal(3300, def);
    }

    [Fact]
    public void ApplyPercentBonuses_FourPiece_DoesNotStackDefToTwentyPct()
    {
        var pre = (Hp: 10_000L, Atk: 5000L, Def: 3000L, Hit: 1000L, Dodge: 2000L, Crit: 800L, Res: 600L);
        long hp = pre.Hp, atk = pre.Atk, def = pre.Def, hit = pre.Hit, dodge = pre.Dodge, crit = pre.Crit, res = pre.Res;
        var set = _config.ArtifactSetEffects.Sets.First(s => s.Key == "meiying");
        var bonus = new ArtifactSetBonusResult(set.DisplayName, 4, 0, null, null);
        ArtifactSetBonusCalculator.ApplyPercentBonuses(
            ref hp, ref atk, ref def, ref hit, ref dodge, ref crit, ref res,
            pre, bonus, _config, []);
        Assert.Equal(2100, dodge);
        Assert.Equal(3300, def);
        Assert.Equal(10_000, hp);
    }

    [Fact]
    public void Resolve_SixEquippedMeiying_ReturnsCombatPowerFlat()
    {
        var p = BuildPlayerWithMeiyingSet(6);
        var bonus = ArtifactSetBonusCalculator.Resolve(p, _config);
        Assert.NotNull(bonus);
        Assert.Equal(6, bonus!.PieceCount);
        Assert.Equal(10_000, bonus.CombatPowerFlat);
        Assert.Contains("魅影", bonus.ActivationLine);
    }

    [Fact]
    public void ToSnapshot_IncludesSetCombatPowerFlat()
    {
        var p = BuildPlayerWithMeiyingSet(6);
        var snap = AttributeCalculator.ToSnapshot(p, 1000, _config);
        var without = AttributeCalculator.CalcCombatPower(
            snap.MaxHp, snap.Attack, snap.Defense, snap.Hit, snap.Dodge, snap.Crit, snap.Resilience);
        Assert.Equal(without + 10_000, snap.CombatPower);
    }

    private static PlayerEntity BuildPlayerWithMeiyingSet(int pieceCount)
    {
        var slots = new[] { "weapon", "hat", "clothes", "bracelet", "belt", "shoes" };
        var data = new ZhengfaEquipmentData();
        for (var i = 0; i < pieceCount && i < slots.Length; i++)
        {
            var id = i + 1;
            data.Bag.Add(new EquipEntry
            {
                Id = id,
                Slot = slots[i],
                Name = $"仙·太虚天籁环『影舞』{i}",
                SetName = "魅影",
                SetKey = "meiying",
                AffixLabel = "影舞"
            });
            data.Equipped[slots[i]] = id;
        }
        var flags = new PlayerFlagsState { EquipmentJson = JsonSerializer.Serialize(data) };
        return new PlayerEntity
        {
            WxId = "test_meiying_set",
            NickName = "测试",
            Level = 120,
            PotConstitution = 100,
            PotStrength = 100,
            PotEndurance = 100,
            PotAgility = 100,
            PlayerFlagsJson = JsonSerializer.Serialize(flags)
        };
    }
}
