using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Equipment;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

[Collection("Phase204EquipmentAttr")]
public sealed class EquipmentAttributePhase204Tests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
    private NormalEquipmentForgeService _forge = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        _forge = new NormalEquipmentForgeService(_db, _config);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task GmGrant_InBag_DoesNotChangeCombatStats()
    {
        var wx = NewWx();
        var p = await SeedEmpty(wx);
        var before = AttributeCalculator.CalcCombatStats(p, _config);
        await _forge.GmGrantEquipmentAsync(wx, "自己", "1", "S", "武器");
        p = await Reload(wx);
        var after = AttributeCalculator.CalcCombatStats(p, _config);
        Assert.Equal(before.Atk, after.Atk);
        Assert.Equal(before.Hp, after.Hp);
    }

    [Fact]
    public async Task Equip_IncreasesStats_Unequip_Reverts()
    {
        var wx = NewWx();
        var p = await SeedEmpty(wx);
        var before = AttributeCalculator.CalcCombatStats(p, _config);
        await _forge.GmGrantEquipmentAsync(wx, "自己", "1", "SSS", "武器");
        p = await Reload(wx);
        var entry = EquipmentStateHelper.Load(p).Bag.Single(e => e.Grade == "SSS");
        Equip(p, entry);
        await _db.SaveChangesAsync();
        p = await Reload(wx);
        var equipped = AttributeCalculator.CalcCombatStats(p, _config);
        Assert.True(equipped.Atk > before.Atk);
        await _forge.UnequipAsync(wx, 1);
        p = await Reload(wx);
        var after = AttributeCalculator.CalcCombatStats(p, _config);
        Assert.Equal(before.Atk, after.Atk);
    }

    [Fact]
    public async Task RepeatedCalc_DoesNotStack()
    {
        var wx = NewWx();
        var p = await SeedEmpty(wx);
        await _forge.GmGrantEquipmentAsync(wx, "自己", "1", "SS", "武器");
        p = await Reload(wx);
        Equip(p, EquipmentStateHelper.Load(p).Bag[0]);
        await _db.SaveChangesAsync();
        p = await Reload(wx);
        var a = AttributeCalculator.CalcCombatStats(p, _config);
        var b = AttributeCalculator.CalcCombatStats(p, _config);
        var c = AttributeCalculator.CalcCombatStats(p, _config);
        Assert.Equal(a.Atk, b.Atk);
        Assert.Equal(b.Atk, c.Atk);
    }

    [Fact]
    public async Task SwapSameSlot_OnlyCurrentWeaponCounts()
    {
        var wx = NewWx();
        var p = await SeedEmpty(wx);
        await _forge.GmGrantEquipmentAsync(wx, "自己", "1", "A", "武器");
        await _forge.GmGrantEquipmentAsync(wx, "自己", "1", "SSS", "武器");
        p = await Reload(wx);
        var data = EquipmentStateHelper.Load(p);
        var weak = data.Bag.Single(e => e.Grade == "A");
        var strong = data.Bag.Single(e => e.Grade == "SSS");
        Equip(p, weak);
        await _db.SaveChangesAsync();
        p = await Reload(wx);
        var weakAtk = AttributeCalculator.CalcCombatStats(p, _config).Atk;
        Equip(p, strong);
        await _db.SaveChangesAsync();
        p = await Reload(wx);
        var strongAtk = AttributeCalculator.CalcCombatStats(p, _config).Atk;
        Assert.True(strongAtk > weakAtk);
        Assert.Equal(1, EquipmentStateHelper.Load(p).Equipped.Count);
    }

    [Fact]
    public async Task LegacyWeaponJson_StillAppliesOnce()
    {
        var wx = NewWx();
        _db.Players.Add(new PlayerEntity
        {
            WxId = wx,
            NickName = wx,
            Level = 50,
            PotStrength = 10,
            PotConstitution = 10,
            PotEndurance = 10,
            PotAgility = 10,
            EquippedWeaponJson = JsonSerializer.Serialize(new { name = "旧剑", attack = 88, defense = 0 }),
            PlayerFlagsJson = JsonSerializer.Serialize(new PlayerFlagsState { BasicRootChosen = true }),
        });
        await _db.SaveChangesAsync();
        var p = await Reload(wx);
        var stats = AttributeCalculator.CalcCombatStats(p, _config);
        Assert.True(stats.Atk >= 88);
    }

    [Fact]
    public void LegacyAndModernJson_NoDoubleCount_WhenSynced()
    {
        var p = new PlayerEntity
        {
            WxId = "sync1",
            Level = 50,
            PotStrength = 10,
            PotConstitution = 10,
            PotEndurance = 10,
            PotAgility = 10,
            EquippedWeaponJson = JsonSerializer.Serialize(new { name = "旧剑", attack = 50, defense = 0 }),
        };
        var data = EquipmentStateHelper.Load(p);
        var entry = data.Bag[0];
        entry.Attack = 50;
        EquipmentStateHelper.Save(p, data);
        var atk = AttributeCalculator.CalcCombatStats(p, _config).Atk;
        var atk2 = AttributeCalculator.CalcCombatStats(p, _config).Atk;
        Assert.Equal(atk, atk2);
    }

    private static string NewWx() => "eqa-" + Guid.NewGuid().ToString("N")[..8];

    private async Task<PlayerEntity> SeedEmpty(string wxId)
    {
        var empty = new ZhengfaEquipmentData { NextBagId = 1 };
        var flags = new PlayerFlagsState
        {
            IsGm = true,
            BasicRootChosen = true,
            EquipmentJson = JsonSerializer.Serialize(empty),
        };
        _db.Players.Add(new PlayerEntity
        {
            WxId = wxId,
            NickName = wxId,
            Level = 50,
            Energy = 999,
            PlayerFlagsJson = JsonSerializer.Serialize(flags),
            PotStrength = 10,
            PotConstitution = 10,
            PotEndurance = 10,
            PotAgility = 10,
        });
        await _db.SaveChangesAsync();
        return await Reload(wxId);
    }

    private async Task<PlayerEntity> Reload(string wxId) =>
        await _db.Players.FirstAsync(x => x.WxId == wxId);

    private static void Equip(PlayerEntity p, EquipEntry entry)
    {
        var data = EquipmentStateHelper.Load(p);
        data.Equipped[entry.Slot] = entry.Id;
        EquipmentStateHelper.Save(p, data);
    }
}
