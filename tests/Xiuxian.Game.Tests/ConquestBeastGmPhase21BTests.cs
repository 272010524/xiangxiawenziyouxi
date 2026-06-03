using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Conquest;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class ConquestBeastGmPhase21BTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
    private ConquestBeastGmOps _gm = null!;
    private ConquestBeastService _beast = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        _beast = new ConquestBeastService(_db, _config);
        _gm = new ConquestBeastGmOps(_db, _beast, NullLogger<ConquestBeastGmOps>.Instance);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task GmStart_WithoutMercenary_SetsPending()
    {
        await SeedGmAsync("gmB1");
        var (ok, _) = await _gm.StartAsync("gmB1", "gmB1", CancellationToken.None);
        Assert.True(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "gmB1");
        var beast = ConquestBeastStateHelper.Load(PlayerFlagsHelper.Load(p));
        Assert.NotNull(beast.ActiveBattleId);
        Assert.Equal(0, ConquestTokenStateHelper.Load(PlayerFlagsHelper.Load(p)).MercenaryAvailable);
    }

    [Fact]
    public async Task GmComplete_GrantsWinWithoutMercenary()
    {
        await SeedGmAsync("gmB2");
        Assert.True((await _gm.StartAsync("gmB2", "gmB2", CancellationToken.None)).Ok);
        var (ok, reply) = await _gm.CompleteAsync("gmB2", "gmB2", CancellationToken.None);
        Assert.True(ok, reply);
        Assert.Contains("胜利", reply);
        var p = await _db.Players.FirstAsync(x => x.WxId == "gmB2");
        Assert.Null(ConquestBeastStateHelper.Load(PlayerFlagsHelper.Load(p)).ActiveBattleId);
        Assert.NotEmpty(ConquestBeastStateHelper.Load(PlayerFlagsHelper.Load(p)).Records);
    }

    [Fact]
    public async Task GmClear_RemovesState()
    {
        await SeedGmAsync("gmB3");
        await _gm.StartAsync("gmB3", "gmB3", CancellationToken.None);
        Assert.True((await _gm.ClearAsync("gmB3", "gmB3", CancellationToken.None)).Ok);
        var beast = ConquestBeastStateHelper.Load(PlayerFlagsHelper.Load(await _db.Players.FirstAsync(x => x.WxId == "gmB3")));
        Assert.Null(beast.ActiveBattleId);
        Assert.Empty(beast.Records);
    }

    [Fact]
    public async Task NonGm_CannotStart()
    {
        await SeedAsync("user1");
        var (ok, reply) = await _gm.StartAsync("user1", "user1", CancellationToken.None);
        Assert.False(ok);
        Assert.Contains("GM", reply);
    }

    private async Task SeedAsync(string wxId)
    {
        if (await _db.Players.AnyAsync(x => x.WxId == wxId)) return;
        _db.Players.Add(new PlayerEntity
        {
            WxId = wxId, NickName = wxId, Level = 91, InventoryJson = "{}", PlayerFlagsJson = "{}",
            CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync();
    }

    private async Task SeedGmAsync(string wxId)
    {
        await SeedAsync(wxId);
        var p = await _db.Players.FirstAsync(x => x.WxId == wxId);
        PlayerFlagsHelper.SetGm(p, true);
        await _db.SaveChangesAsync();
    }
}
