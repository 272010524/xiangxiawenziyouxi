using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Conquest;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class ConquestGmPhase21ATests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private ConquestTokenGmOps _gm = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        _db = new XiuxianDbContext(new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options);
        await _db.Database.EnsureCreatedAsync();
        var config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await config.LoadAsync();
        _gm = new ConquestTokenGmOps(_db, config, NullLogger<ConquestTokenGmOps>.Instance);
        await SeedGm("gm");
        await SeedPlayer("p1");
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Gm_AdjustTokens_AddSetReduce()
    {
        Assert.True((await _gm.AdjustTokensAsync("gm", "p1", "增加", 5, CancellationToken.None)).Ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "p1");
        Assert.Equal(5, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "zhengfaling"));
        Assert.True((await _gm.AdjustTokensAsync("gm", "p1", "减少", 2, CancellationToken.None)).Ok);
        p = await _db.Players.FirstAsync(x => x.WxId == "p1");
        Assert.Equal(3, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "zhengfaling"));
        Assert.True((await _gm.AdjustTokensAsync("gm", "p1", "设置", 10, CancellationToken.None)).Ok);
        p = await _db.Players.FirstAsync(x => x.WxId == "p1");
        Assert.Equal(10, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "zhengfaling"));
    }

    [Fact]
    public async Task Gm_Daily_UnlimitedAndReset()
    {
        var p = await _db.Players.FirstAsync(x => x.WxId == "p1");
        var flags = PlayerFlagsHelper.Load(p);
        ConquestTokenStateHelper.Load(flags).DailyUsed = 300;
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();
        Assert.True((await _gm.AdjustDailyAsync("gm", "p1", "无限", 0, CancellationToken.None)).Ok);
        Assert.True((await _gm.AdjustDailyAsync("gm", "p1", "取消无限", 0, CancellationToken.None)).Ok);
        Assert.True((await _gm.AdjustDailyAsync("gm", "p1", "重置", 0, CancellationToken.None)).Ok);
        p = await _db.Players.FirstAsync(x => x.WxId == "p1");
        Assert.Equal(0, ConquestTokenStateHelper.Load(PlayerFlagsHelper.Load(p)).DailyUsed);
    }

    [Fact]
    public async Task NonGm_Rejected()
    {
        var (ok, reply) = await _gm.AdjustTokensAsync("p1", "p1", "增加", 1, CancellationToken.None);
        Assert.False(ok);
        Assert.Contains("GM", reply);
    }

    private async Task SeedGm(string wxId)
    {
        _db.Players.Add(new PlayerEntity
        {
            WxId = wxId, NickName = wxId, Level = 1, CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync();
        var p = await _db.Players.FirstAsync(x => x.WxId == wxId);
        PlayerFlagsHelper.SetGm(p, true);
        await _db.SaveChangesAsync();
    }

    private async Task SeedPlayer(string wxId)
    {
        _db.Players.Add(new PlayerEntity
        {
            WxId = wxId, NickName = wxId, Level = 1, CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync();
    }
}
