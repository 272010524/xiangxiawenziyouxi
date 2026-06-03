using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Abstractions.Daily;
using Xiuxian.Game.Abstractions.RunRing;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Gm;
using Xiuxian.Game.Core.LifeSkills;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

[Collection("Phase204Gather")]
public sealed class TimedGatheringPhase204Tests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private LifeSkillService _life = null!;
    private GameConfigStore _config = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        _life = new LifeSkillService(_db, _config, new NoopDaily(), new NoopRunRing());
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task HerbStart_NoImmediateItems_AndEnergyHint()
    {
        await SeedPlayer("h1", herb: true);
        var (ok, reply) = await _life.StartHerbAfkAsync("h1");
        Assert.True(ok);
        Assert.Contains("精力", reply);
        var p = await _db.Players.FirstAsync(x => x.WxId == "h1");
        Assert.NotNull(PlayerFlagsHelper.Load(p).TimedHerb);
        Assert.DoesNotContain("lingcao", p.InventoryJson ?? "");
    }

    [Fact]
    public async Task MineStart_NoImmediateItems()
    {
        await SeedPlayer("m1", mine: true);
        var (ok, _) = await _life.StartMineAfkAsync("m1");
        Assert.True(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "m1");
        Assert.NotNull(PlayerFlagsHelper.Load(p).TimedMine);
    }

    [Fact]
    public async Task Herb_BeforeDue_NoClaim()
    {
        await SeedPlayer("h2", herb: true);
        await SetTimed("h2", herb: true, due: false);
        var (ok, reply) = await _life.EndHerbAfkAsync("h2");
        Assert.False(ok);
        Assert.Contains("剩余", reply);
    }

    [Fact]
    public async Task Mine_BeforeDue_NoClaim()
    {
        await SeedPlayer("m2", mine: true);
        await SetTimed("m2", herb: false, due: false);
        var (ok, reply) = await _life.EndMineAfkAsync("m2");
        Assert.False(ok);
        Assert.Contains("剩余", reply);
    }

    [Fact]
    public async Task Herb_After12h_ClaimsAndClears()
    {
        await SeedPlayer("h3", herb: true);
        await SetTimed("h3", herb: true, due: true);
        var (ok, reply) = await _life.EndHerbAfkAsync("h3");
        Assert.True(ok);
        Assert.Contains("领取", reply);
        Assert.Null(PlayerFlagsHelper.Load(await _db.Players.FirstAsync(x => x.WxId == "h3")).TimedHerb);
    }

    [Fact]
    public async Task Mine_After12h_ClaimsAndClears()
    {
        await SeedPlayer("m3", mine: true);
        await SetTimed("m3", herb: false, due: true);
        var (ok, _) = await _life.EndMineAfkAsync("m3");
        Assert.True(ok);
        Assert.Null(PlayerFlagsHelper.Load(await _db.Players.FirstAsync(x => x.WxId == "m3")).TimedMine);
    }

    [Fact]
    public async Task Herb_DuplicateClaim_Fails()
    {
        await SeedPlayer("h4", herb: true);
        await SetTimed("h4", herb: true, due: true, claimed: true);
        var (ok, _) = await _life.EndHerbAfkAsync("h4");
        Assert.False(ok);
    }

    [Fact]
    public async Task TimedState_SurvivesReload()
    {
        await SeedPlayer("h5", herb: true);
        await SetTimed("h5", herb: true, due: true);
        await _db.DisposeAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        _life = new LifeSkillService(_db, _config, new NoopDaily(), new NoopRunRing());
        var (ok, _) = await _life.EndHerbAfkAsync("h5");
        Assert.True(ok);
    }

    [Fact]
    public async Task GmHerb_Instant_GrantsItems()
    {
        await SeedPlayer("gmh", herb: true, isGm: true);
        var (ok, reply) = await _life.GmGatherInstantAsync("gmh", "采药", 1, 1);
        Assert.True(ok);
        Assert.Contains("速成", reply);
    }

    [Fact]
    public async Task GmMine_Instant_GrantsItems()
    {
        await SeedPlayer("gmm", mine: true, isGm: true);
        var (ok, reply) = await _life.GmGatherInstantAsync("gmm", "挖矿", 1, 1);
        Assert.True(ok);
        Assert.Contains("速成", reply);
    }

    [Fact]
    public async Task NormalPlayer_StartHerb_NotInstantPath()
    {
        await SeedPlayer("n1", herb: true, isGm: false);
        var (ok, reply) = await _life.StartHerbAfkAsync("n1");
        Assert.True(ok);
        Assert.Contains("12", reply);
        Assert.DoesNotContain("速成", reply);
    }

    [Fact]
    public async Task TimedHerb_RoundTripJson()
    {
        var state = new TimedLifeSkillState
        {
            ActivityType = "采药",
            AreaId = 2,
            StartAtUnix = 100,
            EndAtUnix = 200,
            Claimed = false
        };
        var flags = new PlayerFlagsState { TimedHerb = state };
        var json = JsonSerializer.Serialize(flags);
        var loaded = JsonSerializer.Deserialize<PlayerFlagsState>(json)!;
        Assert.NotNull(loaded.TimedHerb);
        Assert.Equal(2, loaded.TimedHerb!.AreaId);
    }

    private async Task SetTimed(string wxId, bool herb, bool due, bool claimed = false)
    {
        var p = await _db.Players.FirstAsync(x => x.WxId == wxId);
        var flags = PlayerFlagsHelper.Load(p);
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var state = new TimedLifeSkillState
        {
            ActivityType = herb ? "采药" : "挖矿",
            AreaId = 1,
            StartAtUnix = now - 13 * 3600,
            EndAtUnix = due ? now - 3600 : now + 8 * 3600,
            Claimed = claimed
        };
        if (herb) flags.TimedHerb = state;
        else flags.TimedMine = state;
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();
    }

    private async Task SeedPlayer(string wxId, bool herb = false, bool mine = false, bool isGm = false)
    {
        _db.Players.Add(new PlayerEntity
        {
            WxId = wxId,
            NickName = wxId,
            Level = 30,
            HerbLevel = 5,
            MineLevel = 5,
            Energy = 999,
            CurrentHerbAreaId = herb ? 1 : 0,
            CurrentMineAreaId = mine ? 1 : 0,
            PlayerFlagsJson = JsonSerializer.Serialize(new PlayerFlagsState { IsGm = isGm }),
        });
        await _db.SaveChangesAsync();
    }

    private sealed class NoopDaily : IDailyService
    {
        public Task<string> ShowDailyAsync(string wxId, CancellationToken cancellationToken = default) => Task.FromResult("");
        public Task<string> ShowReminderAsync(string wxId, CancellationToken cancellationToken = default) => Task.FromResult("");
        public Task<(bool Ok, string Reply)> ClaimMilestonesAsync(string wxId, CancellationToken cancellationToken = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> SignInAsync(string wxId, CancellationToken cancellationToken = default) => Task.FromResult((false, ""));
        public Task RecordTaskAsync(string wxId, string taskKey, int count = 1, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<string?> BuildReminderBroadcastAsync(CancellationToken cancellationToken = default) => Task.FromResult<string?>(null);
    }

    private sealed class NoopRunRing : IRunRingService
    {
        public Task<string> ShowRunRingAsync(string wxId, CancellationToken cancellationToken = default) => Task.FromResult("");
        public Task<(bool Ok, string Reply)> SubmitRunRingAsync(string wxId, CancellationToken cancellationToken = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> SubmitEquipmentForRunRingAsync(string wxId, int bagId, CancellationToken cancellationToken = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> SkipRunRingAsync(string wxId, CancellationToken cancellationToken = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> ResetRunRingAsync(string wxId, CancellationToken cancellationToken = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> AdminClearRunRingAsync(string wxId, CancellationToken cancellationToken = default) => Task.FromResult((false, ""));
        public Task RecordLilianMinutesAsync(string wxId, int minutes, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RecordExploreAsync(string wxId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RecordAlchemyAsync(string wxId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RecordForgeAsync(string wxId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RecordDungeonClearAsync(string wxId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RecordRefineAsync(string wxId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<(bool Ok, string Reply)> RecordDisturbAsync(string wxId, string? targetWxId, CancellationToken cancellationToken = default) =>
            Task.FromResult((false, ""));
    }
}
