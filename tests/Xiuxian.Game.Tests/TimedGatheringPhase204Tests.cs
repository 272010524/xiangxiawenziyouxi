using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Abstractions.Daily;
using Xiuxian.Game.Abstractions.RunRing;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.LifeSkills;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class TimedGatheringPhase204Tests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private LifeSkillService _life = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        var config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await config.LoadAsync();
        _life = new LifeSkillService(_db, config, new NoopDaily(), new NoopRunRing());
        _db.Players.Add(new PlayerEntity
        {
            WxId = "herb1",
            NickName = "采药人",
            Level = 30,
            HerbLevel = 5,
            Energy = 999,
            CurrentHerbAreaId = 1,
            PlayerFlagsJson = "{}",
        });
        await _db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task HerbStart_DoesNotGrantItemsImmediately()
    {
        var (ok, _) = await _life.StartHerbAfkAsync("herb1");
        Assert.True(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "herb1");
        var invBefore = p.InventoryJson;
        Assert.NotNull(PlayerFlagsHelper.Load(p).TimedHerb);
        Assert.Equal(invBefore, p.InventoryJson);
    }

    [Fact]
    public async Task HerbClaim_BeforeDue_NoRewards()
    {
        var p = await _db.Players.FirstAsync(x => x.WxId == "herb1");
        var flags = PlayerFlagsHelper.Load(p);
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        flags.TimedHerb = new TimedLifeSkillState
        {
            ActivityType = "采药",
            AreaId = 1,
            StartAtUnix = now - 3600,
            EndAtUnix = now + 8 * 3600,
            Claimed = false
        };
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();
        var (ok, reply) = await _life.EndHerbAfkAsync("herb1");
        Assert.False(ok);
        Assert.Contains("剩余", reply);
    }

    [Fact]
    public async Task HerbClaim_Duplicate_Fails()
    {
        var p = await _db.Players.FirstAsync(x => x.WxId == "herb1");
        var flags = PlayerFlagsHelper.Load(p);
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        flags.TimedHerb = new TimedLifeSkillState
        {
            ActivityType = "采药",
            AreaId = 1,
            StartAtUnix = now - 13 * 3600,
            EndAtUnix = now - 3600,
            Claimed = true
        };
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();
        var (ok, _) = await _life.EndHerbAfkAsync("herb1");
        Assert.False(ok);
    }

    [Fact]
    public async Task HerbClaim_After12Hours_GrantsRewards()
    {
        var p = await _db.Players.FirstAsync(x => x.WxId == "herb1");
        var flags = PlayerFlagsHelper.Load(p);
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        flags.TimedHerb = new TimedLifeSkillState
        {
            ActivityType = "采药",
            AreaId = 1,
            StartAtUnix = now - 13 * 3600,
            EndAtUnix = now - 3600,
            Claimed = false
        };
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();
        var (ok, reply) = await _life.EndHerbAfkAsync("herb1");
        Assert.True(ok);
        Assert.Contains("领取", reply);
        p = await _db.Players.FirstAsync(x => x.WxId == "herb1");
        Assert.Null(PlayerFlagsHelper.Load(p).TimedHerb);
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
        public Task RecordLilianMinutesAsync(string wxId, int minutes, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RecordExploreAsync(string wxId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RecordAlchemyAsync(string wxId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RecordForgeAsync(string wxId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RecordDungeonClearAsync(string wxId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RecordRefineAsync(string wxId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
