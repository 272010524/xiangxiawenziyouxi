using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Equipment;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

[Collection("Phase204Equipment")]
public sealed class EquipmentForgePhase22ATests : IAsyncLifetime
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
    public async Task GmGrant_EX_Rejected()
    {
        await SeedGm("gm1");
        var (ok, _) = await _forge.GmGrantEquipmentAsync("gm1", "自己", "1", "EX", "武器");
        Assert.False(ok);
    }

    [Fact]
    public async Task GmGrant_GoesToBag_NotEquipped()
    {
        var wx = "eq-bag-" + Guid.NewGuid().ToString("N")[..8];
        await SeedGm(wx);
        var (ok, _) = await _forge.GmGrantEquipmentAsync(wx, "自己", "1", "A", "武器");
        Assert.True(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == wx);
        var data = EquipmentStateHelper.Load(p);
        var granted = data.Bag.Single(e => e.Grade == "A" && e.Slot == "weapon");
        Assert.False(data.Equipped.ContainsValue(granted.Id));
    }

    [Fact]
    public async Task EquipAndUnequip_StateRoundTrip()
    {
        var wx = "eq-wear-" + Guid.NewGuid().ToString("N")[..8];
        await SeedGm(wx);
        await _forge.GmGrantEquipmentAsync(wx, "自己", "1", "S", "武器");
        var p = await _db.Players.FirstAsync(x => x.WxId == wx);
        var data = EquipmentStateHelper.Load(p);
        var entry = data.Bag[0];
        data.Equipped[entry.Slot] = entry.Id;
        EquipmentStateHelper.Save(p, data);
        await _db.SaveChangesAsync();
        Assert.True(EquipmentStateHelper.Load(p).Equipped.ContainsValue(entry.Id));
        var (ok, _) = await _forge.UnequipAsync(wx, 1);
        Assert.True(ok);
        Assert.False(EquipmentStateHelper.Load(await _db.Players.FirstAsync(x => x.WxId == wx)).Equipped.ContainsValue(entry.Id));
    }

    [Fact]
    public async Task GmDelete_Equipped_Rejected()
    {
        await SeedGm("gm4");
        await _forge.GmGrantEquipmentAsync("gm4", "自己", "1", "B", "武器");
        var p = await _db.Players.FirstAsync(x => x.WxId == "gm4");
        var data = EquipmentStateHelper.Load(p);
        var entry = data.Bag[0];
        data.Equipped[entry.Slot] = entry.Id;
        EquipmentStateHelper.Save(p, data);
        await _db.SaveChangesAsync();
        var (ok, msg) = await _forge.GmDeleteEquipmentAsync("gm4", "自己", 1);
        Assert.False(ok);
        Assert.Contains("取下", msg);
    }

    [Fact]
    public async Task GmGrant_InBag_DoesNotChangeAtk()
    {
        var wx = "eq-atk-" + Guid.NewGuid().ToString("N")[..8];
        await SeedEmpty(wx);
        var p = await _db.Players.FirstAsync(x => x.WxId == wx);
        var before = AttributeCalculator.CalcCombatStats(p, _config).Atk;
        await _forge.GmGrantEquipmentAsync(wx, "自己", "1", "SSS", "武器");
        p = await _db.Players.FirstAsync(x => x.WxId == wx);
        Assert.Equal(before, AttributeCalculator.CalcCombatStats(p, _config).Atk);
    }

    [Fact]
    public async Task Forge_InsufficientMaterials_Fails()
    {
        var wx = "forge-fail-" + Guid.NewGuid().ToString("N")[..8];
        await SeedEmpty(wx, xuantie: 0);
        var (ok, msg) = await _forge.ForgeAsync(wx, "1", "武器");
        Assert.False(ok);
        Assert.Contains("缺少", msg);
        var p = await _db.Players.FirstAsync(x => x.WxId == wx);
        Assert.Empty(EquipmentStateHelper.Load(p).Bag.Where(e => e.Slot == "weapon" && e.Grade != "B"));
    }

    [Fact]
    public async Task Forge_ConsumesMaterials_OnAttempt()
    {
        var wx = "forge-cost-" + Guid.NewGuid().ToString("N")[..8];
        await SeedEmpty(wx, xuantie: 200);
        var before = InventoryHelper.Get(InventoryHelper.Parse((await _db.Players.FirstAsync(x => x.WxId == wx)).InventoryJson), "xuantie");
        _ = await _forge.ForgeAsync(wx, "1", "武器");
        var after = InventoryHelper.Get(InventoryHelper.Parse((await _db.Players.FirstAsync(x => x.WxId == wx)).InventoryJson), "xuantie");
        Assert.True(after < before);
    }

    [Fact]
    public async Task Forge_Success_AddsForgeExp()
    {
        var wx = "forge-exp-" + Guid.NewGuid().ToString("N")[..8];
        await SeedEmpty(wx, xuantie: 5000);
        var p = await _db.Players.FirstAsync(x => x.WxId == wx);
        var expBefore = p.ForgeExp;
        for (var i = 0; i < 30 && p.ForgeExp == expBefore; i++)
        {
            await _forge.ForgeAsync(wx, "1", "武器");
            p = await _db.Players.FirstAsync(x => x.WxId == wx);
        }
        Assert.True(p.ForgeExp > expBefore);
    }

    [Fact]
    public async Task LegacyEquipmentJson_LoadsWithoutError()
    {
        var wx = "legacy-eq-" + Guid.NewGuid().ToString("N")[..8];
        _db.Players.Add(new PlayerEntity
        {
            WxId = wx,
            NickName = wx,
            Level = 50,
            EquippedWeaponJson = """{"name":"凡铁","attack":12,"defense":0}""",
            PlayerFlagsJson = "{}",
            PotStrength = 10,
            PotConstitution = 10,
            PotEndurance = 10,
            PotAgility = 10,
        });
        await _db.SaveChangesAsync();
        var p = await _db.Players.FirstAsync(x => x.WxId == wx);
        var data = EquipmentStateHelper.Load(p);
        Assert.NotEmpty(data.Bag);
        _ = AttributeCalculator.CalcCombatStats(p, _config);
    }

    [Fact]
    public void ActiveGradeRates_NoEx_AndReasonableSum()
    {
        Assert.DoesNotContain(_config.EquipmentGradeRates.DefaultRates, r => r.Grade.Equals("EX", StringComparison.OrdinalIgnoreCase));
        var total = _config.EquipmentGradeRates.DefaultRates.Sum(r => r.Weight);
        Assert.True(Math.Abs(total - 100) < 1 || Math.Abs(total - 1) < 0.01);
    }

    [Fact]
    public async Task Forge_MultipleRolls_NeverEx()
    {
        await SeedGm("p4");
        for (var i = 0; i < 20; i++)
        {
            var e = NormalEquipmentGenerator.Generate(_config, "1", "weapon");
            Assert.NotEqual("EX", e.Grade, StringComparer.OrdinalIgnoreCase);
        }
    }

    private Task SeedGm(string wxId) => SeedEmpty(wxId, isGm: true, xuantie: 9999);

    private async Task SeedEmpty(string wxId, bool isGm = true, int xuantie = 9999)
    {
        var empty = new ZhengfaEquipmentData { NextBagId = 1 };
        var flags = new PlayerFlagsState
        {
            IsGm = isGm,
            BasicRootChosen = true,
            EquipmentJson = System.Text.Json.JsonSerializer.Serialize(empty),
        };
        _db.Players.Add(new PlayerEntity
        {
            WxId = wxId,
            NickName = wxId,
            Level = 50,
            Energy = 999,
            InventoryJson = $"{{\"xuantie\":{xuantie}}}",
            PlayerFlagsJson = System.Text.Json.JsonSerializer.Serialize(flags),
            PotStrength = 10,
            PotConstitution = 10,
            PotEndurance = 10,
            PotAgility = 10,
        });
        await _db.SaveChangesAsync();
    }
}
