using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Gm;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Tianji;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

[Collection("Phase204Tianji")]
public sealed class TianjiShopPhase204Tests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
    private TianjiShopService _shop = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        _shop = new TianjiShopService(_db, _config);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public void Menu_Has19Entries()
    {
        Assert.Equal(19, _config.TianjiShop.Entries.Count);
    }

    [Fact]
    public async Task Exchange_Item_DeductsPoints()
    {
        await Seed("p1", 500);
        var (ok, _) = await _shop.ExchangeAsync("p1", 1, 1);
        Assert.True(ok);
        var flags = PlayerFlagsHelper.Load(await _db.Players.FirstAsync(x => x.WxId == "p1"));
        Assert.Equal(0, flags.TianjiPoints);
        Assert.True(InventoryHelper.Get(InventoryHelper.Parse((await _db.Players.FirstAsync(x => x.WxId == "p1")).InventoryJson), "xianqi_benyuan") >= 1);
    }

    [Fact]
    public async Task Exchange_InsufficientPoints_NoDeduction()
    {
        await Seed("p2", 10);
        var (ok, _) = await _shop.ExchangeAsync("p2", 1, 1);
        Assert.False(ok);
        var flags = PlayerFlagsHelper.Load(await _db.Players.FirstAsync(x => x.WxId == "p2"));
        Assert.Equal(10, flags.TianjiPoints);
    }

    [Fact]
    public async Task Exchange_NormalDungeon_GoesToTianjiNotGm()
    {
        await Seed("p3", 100);
        var (ok, _) = await _shop.ExchangeAsync("p3", 12, 1);
        Assert.True(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "p3");
        var flags = PlayerFlagsHelper.Load(p);
        Assert.Equal(1, flags.TianjiRunBonuses.GetValueOrDefault(GmOpsConstants.RunNormalDungeon));
        Assert.Equal(0, flags.GmRunCountAdjustments.GetValueOrDefault(GmOpsConstants.RunNormalDungeon));
        Assert.True(InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "fubenlingpai") >= 1);
    }

    [Fact]
    public async Task Exchange_Battlefield_SeparateFromDungeon()
    {
        await Seed("p4", 200);
        await _shop.ExchangeAsync("p4", 12, 1);
        var (ok, _) = await _shop.ExchangeAsync("p4", 15, 1);
        Assert.True(ok);
        var flags = PlayerFlagsHelper.Load(await _db.Players.FirstAsync(x => x.WxId == "p4"));
        Assert.Equal(1, flags.TianjiRunBonuses.GetValueOrDefault(GmOpsConstants.RunNormalDungeon));
        Assert.Equal(10, flags.TianjiRunBonuses.GetValueOrDefault(GmOpsConstants.RunBattlefield));
    }

    [Fact]
    public async Task Exchange_Expedition_GoesToExpeditionState()
    {
        await Seed("p6", 2000);
        var (ok, _) = await _shop.ExchangeAsync("p6", 18, 1);
        Assert.True(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "p6");
        Assert.Contains("bonusWeeklyRuns", p.ExpeditionDungeonJson, StringComparison.OrdinalIgnoreCase);
        var flags = PlayerFlagsHelper.Load(p);
        Assert.True(flags.TianjiRunBonuses.GetValueOrDefault(GmOpsConstants.RunExpeditionDungeon) >= 1);
    }

    [Fact]
    public async Task Exchange_HardDungeon_SeparateFromNormal()
    {
        await Seed("p7", 500);
        await _shop.ExchangeAsync("p7", 12, 1);
        var (ok, _) = await _shop.ExchangeAsync("p7", 13, 1);
        Assert.True(ok);
        var flags = PlayerFlagsHelper.Load(await _db.Players.FirstAsync(x => x.WxId == "p7"));
        Assert.Equal(1, flags.TianjiRunBonuses.GetValueOrDefault(GmOpsConstants.RunNormalDungeon));
        Assert.Equal(1, flags.TianjiRunBonuses.GetValueOrDefault(GmOpsConstants.RunHardDungeon));
    }

    [Fact]
    public async Task Exchange_DailyLimit_BatchFailsWithoutDeduct()
    {
        await Seed("p5", 10_000);
        await _shop.ExchangeAsync("p5", 12, 1);
        var before = PlayerFlagsHelper.Load(await _db.Players.FirstAsync(x => x.WxId == "p5")).TianjiPoints;
        var (ok, _) = await _shop.ExchangeAsync("p5", 12, 1);
        Assert.False(ok);
        var after = PlayerFlagsHelper.Load(await _db.Players.FirstAsync(x => x.WxId == "p5")).TianjiPoints;
        Assert.Equal(before, after);
    }

    [Fact]
    public async Task Exchange_Item15_BattlefieldOnly()
    {
        await Seed("p8", 100);
        var (ok, _) = await _shop.ExchangeAsync("p8", 15, 1);
        Assert.True(ok);
        var flags = PlayerFlagsHelper.Load(await _db.Players.FirstAsync(x => x.WxId == "p8"));
        Assert.Equal(10, flags.TianjiRunBonuses.GetValueOrDefault(GmOpsConstants.RunBattlefield));
        Assert.Equal(0, flags.TianjiRunBonuses.GetValueOrDefault(GmOpsConstants.RunNormalDungeon));
    }

    [Fact]
    public async Task Exchange_BatchOverLimit_NoPointLoss()
    {
        await Seed("p9", 5000);
        await _shop.ExchangeAsync("p9", 12, 1);
        var before = PlayerFlagsHelper.Load(await _db.Players.FirstAsync(x => x.WxId == "p9")).TianjiPoints;
        var (ok, _) = await _shop.ExchangeAsync("p9", 12, 2);
        Assert.False(ok);
        Assert.Equal(before, PlayerFlagsHelper.Load(await _db.Players.FirstAsync(x => x.WxId == "p9")).TianjiPoints);
    }

    private async Task Seed(string wxId, int points)
    {
        var flags = new PlayerFlagsState { TianjiPoints = points, BasicRootChosen = true };
        _db.Players.Add(new PlayerEntity
        {
            WxId = wxId,
            NickName = wxId,
            Level = 50,
            RealmName = "测试",
            PlayerFlagsJson = System.Text.Json.JsonSerializer.Serialize(flags),
        });
        await _db.SaveChangesAsync();
    }
}
