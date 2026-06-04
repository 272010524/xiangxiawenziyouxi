using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Kunlun;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

/// <summary>阶段 13.1 命令链路冒烟（服务层直调）。</summary>
public sealed class KunlunSmokeTests : IAsyncLifetime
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
        _db.KunlunServerStates.Add(new KunlunServerStateEntity { Id = 1 });
        await _db.SaveChangesAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        _kunlun = new KunlunService(_db, _config, new StubKunlunCultivationRoomService(), (_, _) => 20);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private async Task<PlayerEntity> SeedAsync(int rep = 0, int feathers = 100000, int level = 91)
    {
        var p = new PlayerEntity
        {
            WxId = "wx-smoke",
            Level = level,
            KunlunFeathers = feathers,
            KunlunReputation = rep,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        _db.Players.Add(p);
        await _db.SaveChangesAsync();
        return p;
    }

    [Fact]
    public async Task Smoke_AllPrimaryFlows()
    {
        await SeedAsync();
        Assert.Contains("昆仑山", await _kunlun.ShowKunlunAsync("wx-smoke"));
        Assert.Contains("捐献", await _kunlun.ShowDonateMenuAsync("wx-smoke"));
        Assert.Contains("灵草", await _kunlun.ShowDonateCategoryAsync("wx-smoke", "herb", 1));

        var inv = InventoryHelper.Parse((await _db.Players.FirstAsync(x => x.WxId == "wx-smoke")).InventoryJson);
        InventoryHelper.Add(inv, "zaohua_qinglian", 30);
        InventoryHelper.Save(await _db.Players.FirstAsync(x => x.WxId == "wx-smoke"), inv);
        await _db.SaveChangesAsync();

        var herbPage = await _kunlun.ShowDonateCategoryAsync("wx-smoke", "herb", 1);
        Assert.Contains("39.造化青莲", herbPage);
        Assert.True((await _kunlun.DonateMaterialAsync("wx-smoke", "herb", 39, 2)).Ok);
        var inv2 = InventoryHelper.Parse((await _db.Players.FirstAsync(x => x.WxId == "wx-smoke")).InventoryJson);
        InventoryHelper.Add(inv2, "lingcao", 50);
        InventoryHelper.Add(inv2, "xiancao", 25);
        InventoryHelper.Save(await _db.Players.FirstAsync(x => x.WxId == "wx-smoke"), inv2);
        await _db.SaveChangesAsync();
        Assert.True((await _kunlun.BatchDonateMaterialOneAsync("wx-smoke", "herb", 1)).Ok);
        Assert.True((await _kunlun.BatchDonateMaterialAllAsync("wx-smoke", "herb")).Ok);

        var p = await _db.Players.FirstAsync(x => x.WxId == "wx-smoke");
        var server = await _db.KunlunServerStates.FirstAsync();
        Assert.True(p.KunlunFeathers > 100000);
        Assert.True(server.TotalContribution > 0);

        Assert.True((await _kunlun.ExchangeAsync("wx-smoke", 1, 1)).Ok);
        Assert.True((await _kunlun.ExchangeAsync("wx-smoke", 1, 2)).Ok);

        p.KunlunReputation = 79990;
        await _db.SaveChangesAsync();
        var chest = await _kunlun.UseReputationChestAsync("wx-smoke", 1);
        Assert.True(chest.Ok);
        p = await _db.Players.FirstAsync(x => x.WxId == "wx-smoke");
        Assert.Equal(80000, p.KunlunReputation);
        Assert.Contains("传奇", chest.Reply);

        p.KunlunReputation = 80000;
        p.KunlunWeeklyClaimIsoWeek = null;
        await _db.SaveChangesAsync();
        Assert.True((await _kunlun.ClaimWeeklyAsync("wx-smoke")).Ok);
        Assert.False((await _kunlun.ClaimWeeklyAsync("wx-smoke")).Ok);
    }
}
