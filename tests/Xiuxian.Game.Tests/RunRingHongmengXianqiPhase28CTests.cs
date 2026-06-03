using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Abstractions.RunRing;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.RunRing;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;
using static Xiuxian.Game.Core.RunRing.RunRingBoxStateHelper;

namespace Xiuxian.Game.Tests;

public sealed class RunRingHongmengXianqiPhase28CTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
    private IRunRingBoxService _boxes = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        _boxes = new RunRingBoxService(_db, _config);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task UseXianqi_OncePerDay()
    {
        await SeedAsync("wx1", xianqi: 2, level: 120);
        Assert.True((await _boxes.UseHongmengXianqiAsync("wx1")).Ok);
        var (ok2, _) = await _boxes.UseHongmengXianqiAsync("wx1");
        Assert.False(ok2);
    }

    [Fact]
    public async Task UseXianqi_SecondFailsWithoutDeduct()
    {
        await SeedAsync("wx1", xianqi: 1, level: 120);
        Assert.True((await _boxes.UseHongmengXianqiAsync("wx1")).Ok);
        var (ok, _) = await _boxes.UseHongmengXianqiAsync("wx1");
        Assert.False(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        Assert.Equal(0, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "hongmeng_xianqi"));
    }

    [Fact]
    public async Task DailyReset_AllowsUseAgain()
    {
        await SeedAsync("wx1", xianqi: 1, level: 100);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var flags = PlayerFlagsHelper.Load(p);
        var st = Load(flags);
        st.HongmengXianqiDailyUsed = true;
        st.HongmengXianqiDailyResetKey = "2020-01-01";
        Save(flags, st);
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();
        Assert.True((await _boxes.UseHongmengXianqiAsync("wx1")).Ok);
    }

    [Theory]
    [InlineData(100, 1.0)]
    [InlineData(160, 1.0)]
    [InlineData(161, 0.7)]
    [InlineData(200, 0.7)]
    [InlineData(201, 0.6)]
    [InlineData(230, 0.6)]
    [InlineData(231, 0.45)]
    [InlineData(250, 0.45)]
    [InlineData(251, 0.3333)]
    [InlineData(300, 0.3333)]
    public void ExpPercent_ByLevel(int level, double expected)
    {
        var pct = RunRingHongmengXianqiExpHelper.ResolvePercent(level, _config.RunRingBoxes.HongmengXianqi);
        Assert.InRange(pct, expected - 0.001, expected + 0.001);
    }

    [Theory]
    [InlineData(120, 1.0)]
    [InlineData(180, 0.7)]
    [InlineData(220, 0.6)]
    [InlineData(240, 0.45)]
    [InlineData(260, 0.3333)]
    public async Task UseXianqi_GrantsExpectedCultivation(int level, double pct)
    {
        await SeedAsync("wx1", xianqi: 1, level: level);
        var need = _config.GetExpToNext(level);
        var before = (await _db.Players.FirstAsync(x => x.WxId == "wx1")).Cultivation;
        Assert.True((await _boxes.UseHongmengXianqiAsync("wx1")).Ok);
        var after = (await _db.Players.FirstAsync(x => x.WxId == "wx1")).Cultivation;
        var gain = after - before;
        Assert.InRange(gain, (long)(need * pct * 0.99), (long)(need * pct * 1.01) + 1);
    }

    private async Task SeedAsync(string wxId, int xianqi = 0, int level = 100)
    {
        if (await _db.Players.AnyAsync(x => x.WxId == wxId))
            await _db.Players.Where(x => x.WxId == wxId).ExecuteDeleteAsync();
        var inv = new Dictionary<string, int>();
        if (xianqi > 0) inv["hongmeng_xianqi"] = xianqi;
        _db.Players.Add(new PlayerEntity
        {
            WxId = wxId,
            NickName = wxId,
            Level = level,
            Cultivation = 0,
            InventoryJson = InventoryHelper.Serialize(inv),
            PlayerFlagsJson = "{}",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync();
    }
}
