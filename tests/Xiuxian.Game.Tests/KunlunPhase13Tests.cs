using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Equipment;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Kunlun;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class KunlunPhase13Tests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
    private KunlunService _kunlun = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _db.KunlunServerStates.Add(new KunlunServerStateEntity { Id = 1, TotalContribution = 0 });
        await _db.SaveChangesAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        _kunlun = new KunlunService(_db, _config, new StubKunlunCultivationRoomService());
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private async Task<PlayerEntity> SeedPlayerAsync(int level = 91, int feathers = 50000)
    {
        var p = new PlayerEntity
        {
            WxId = "wx-kl",
            NickName = "测试",
            Level = level,
            KunlunFeathers = feathers,
            KunlunReputation = 0,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        _db.Players.Add(p);
        await _db.SaveChangesAsync();
        return p;
    }

    [Fact]
    public async Task ShowKunlun_IncludesReputationAndShop()
    {
        await SeedPlayerAsync();
        var text = await _kunlun.ShowKunlunAsync("wx-kl");
        Assert.Contains("昆仑山", text);
        Assert.Contains("声望", text);
        Assert.Contains("昆仑山声望宝箱", text);
    }

    [Fact]
    public async Task DonateHerb_SpecificIndex_IncreasesContribution()
    {
        var p = await SeedPlayerAsync();
        var inv = InventoryHelper.Parse(p.InventoryJson);
        InventoryHelper.Add(inv, "zaohua_qinglian", 5);
        InventoryHelper.Save(p, inv);
        await _db.SaveChangesAsync();
        var (ok, reply) = await _kunlun.DonateMaterialAsync("wx-kl", "herb", 39, 2);
        Assert.True(ok);
        Assert.Contains("+20贡献", reply);
        var updated = await _db.Players.FirstAsync(x => x.WxId == "wx-kl");
        Assert.True(updated.KunlunFeathers > 50000);
    }

    [Fact]
    public async Task DonateHerb_FirstEntry_DailyLimit100()
    {
        var p = await SeedPlayerAsync();
        var inv = InventoryHelper.Parse(p.InventoryJson);
        InventoryHelper.Add(inv, "lingcao", 150);
        InventoryHelper.Save(p, inv);
        await _db.SaveChangesAsync();
        var (ok, _) = await _kunlun.DonateMaterialAsync("wx-kl", "herb", 1, 200);
        Assert.True(ok);
        var updated = await _db.Players.FirstAsync(x => x.WxId == "wx-kl");
        Assert.Contains("\"herb_1\":100", updated.KunlunDonationDailyJson);
    }

    [Fact]
    public async Task BatchDonateEquipment_Default_SkipsSGrade()
    {
        var p = await SeedPlayerAsync();
        var data = EquipmentStateHelper.Load(p);
        data.Bag.Clear();
        data.Equipped.Clear();
        data.Bag.Add(new EquipEntry { Id = 1, Slot = "weapon", Name = "A剑", Grade = "A", Attack = 1 });
        data.Bag.Add(new EquipEntry { Id = 2, Slot = "hat", Name = "S帽", Grade = "S", Attack = 1 });
        data.Bag.Add(new EquipEntry { Id = 3, Slot = "shoes", Name = "SS鞋", Grade = "SS", Attack = 1 });
        EquipmentStateHelper.Save(p, data);
        await _db.SaveChangesAsync();
        var (ok, _) = await _kunlun.BatchDonateEquipmentAsync("wx-kl", null, sOnly: false);
        Assert.True(ok);
        var after = EquipmentStateHelper.Load(await _db.Players.FirstAsync(x => x.WxId == "wx-kl"));
        Assert.Equal(2, after.Bag.Count);
        Assert.DoesNotContain(after.Bag, e => e.Grade == "A");
    }

    [Fact]
    public async Task BatchDonateEquipment_SOnly_DonatesOnlyS()
    {
        var p = await SeedPlayerAsync();
        var data = EquipmentStateHelper.Load(p);
        data.Bag.Clear();
        data.Equipped.Clear();
        data.Bag.Add(new EquipEntry { Id = 1, Name = "A", Grade = "A", Slot = "weapon", Attack = 1 });
        data.Bag.Add(new EquipEntry { Id = 2, Name = "S1", Grade = "S", Slot = "hat", Attack = 1 });
        data.Bag.Add(new EquipEntry { Id = 3, Name = "SS1", Grade = "SS", Slot = "shoes", Attack = 1 });
        EquipmentStateHelper.Save(p, data);
        await _db.SaveChangesAsync();
        var (ok, _) = await _kunlun.BatchDonateEquipmentAsync("wx-kl", null, sOnly: true);
        Assert.True(ok);
        var after = EquipmentStateHelper.Load(await _db.Players.FirstAsync(x => x.WxId == "wx-kl"));
        Assert.Equal(2, after.Bag.Count);
        Assert.DoesNotContain(after.Bag, e => e.Grade == "S");
    }

    [Fact]
    public async Task Exchange_InsufficientContribution_FailsAtomically()
    {
        await SeedPlayerAsync(feathers: 100);
        var before = await _db.Players.FirstAsync(x => x.WxId == "wx-kl");
        var invBefore = before.InventoryJson;
        var (ok, _) = await _kunlun.ExchangeAsync("wx-kl", 5, 1);
        Assert.False(ok);
        var after = await _db.Players.FirstAsync(x => x.WxId == "wx-kl");
        Assert.Equal(100, after.KunlunFeathers);
        Assert.Equal(invBefore, after.InventoryJson);
    }

    [Fact]
    public async Task ClaimWeekly_LegendTier_GrantsRewards()
    {
        var p = await SeedPlayerAsync();
        p.KunlunReputation = 80000;
        await _db.SaveChangesAsync();
        var (ok, reply) = await _kunlun.ClaimWeeklyAsync("wx-kl");
        Assert.True(ok);
        Assert.Contains("传奇", reply);
        var updated = await _db.Players.FirstAsync(x => x.WxId == "wx-kl");
        Assert.NotNull(updated.KunlunWeeklyClaimIsoWeek);
    }

    [Fact]
    public async Task ClaimWeekly_Stranger_Fails()
    {
        await SeedPlayerAsync();
        var (ok, _) = await _kunlun.ClaimWeeklyAsync("wx-kl");
        Assert.False(ok);
    }

    [Fact]
    public async Task ReputationChest_RandomInRange_Capped()
    {
        var p = await SeedPlayerAsync();
        var inv = InventoryHelper.Parse(p.InventoryJson);
        InventoryHelper.Add(inv, "kunlun_box", 3);
        InventoryHelper.Save(p, inv);
        p.KunlunReputation = 79990;
        await _db.SaveChangesAsync();
        _kunlun = new KunlunService(_db, _config, new StubKunlunCultivationRoomService(), (_, _) => 20);
        var (ok, reply) = await _kunlun.UseReputationChestAsync("wx-kl", 2);
        Assert.True(ok);
        var updated = await _db.Players.FirstAsync(x => x.WxId == "wx-kl");
        Assert.Equal(80000, updated.KunlunReputation);
        Assert.Contains("传奇", reply);
    }

    [Fact]
    public async Task DonateMaterial_InvalidIndex_ReturnsCmdError()
    {
        await SeedPlayerAsync();
        var (ok, reply) = await _kunlun.DonateMaterialAsync("wx-kl", "herb", 9999, 1);
        Assert.False(ok);
        Assert.Equal("❌指令错误", reply);
    }
}
