using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Battlefield;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class BattlefieldPhase15Tests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
    private BattlefieldService _bf = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        _bf = new BattlefieldService(_db, _config);
        Assert.Equal(14, _config.BattlefieldRanks.Ranks.Count);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public void Config_EliteWeeklySeason_50_50()
    {
        var e = _config.BattlefieldRewards.RewardsByRankId["3"];
        Assert.NotNull(e.Weekly);
        Assert.Equal(50, e.Weekly!.KunlunReputation);
        Assert.Equal(50, e.Weekly.BattlefieldMerit);
        Assert.NotNull(e.Season);
        Assert.Equal(50, e.Season!.KunlunReputation);
        Assert.Equal(50, e.Season.BattlefieldMerit);
    }

    [Fact]
    public void Config_Rank4_Season_IsWeeklyTimes3()
    {
        var e = _config.BattlefieldRewards.RewardsByRankId["4"];
        Assert.Equal(e.Weekly!.BattlefieldMerit * 3, e.Season!.BattlefieldMerit);
    }

    [Fact]
    public async Task LegacyPlayer_HasDefaultRank()
    {
        _db.Players.Add(new PlayerEntity
        {
            WxId = "wx-old",
            Level = 100,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync();
        var text = await _bf.ShowBattlefieldAsync("wx-old");
        Assert.Contains("征伐新兵", text);
        Assert.Contains("赛季战功", text);
    }

    [Fact]
    public async Task WeeklyClaim_Elite_GrantsDualMerit_AndKunlunCap()
    {
        var p = new PlayerEntity
        {
            WxId = "wx-w",
            Level = 100,
            BattlefieldRankId = 3,
            BattlefieldStars = 5,
            KunlunReputation = 79990,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        _db.Players.Add(p);
        await _db.SaveChangesAsync();
        var (ok, _) = await _bf.ClaimWeeklyRewardAsync("wx-w");
        Assert.True(ok);
        var u = await _db.Players.FirstAsync(x => x.WxId == "wx-w");
        Assert.Equal(80000, u.KunlunReputation);
        Assert.Equal(50, u.BattlefieldMerit);
        Assert.Equal(50, u.SeasonBattlefieldMerit);
    }

    [Fact]
    public async Task MeritExchange_OnlyDeductsBattlefieldMerit()
    {
        var p = new PlayerEntity
        {
            WxId = "wx-m",
            Level = 100,
            BattlefieldRankId = 14,
            BattlefieldMerit = 500,
            SeasonBattlefieldMerit = 9999,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        _db.Players.Add(p);
        await _db.SaveChangesAsync();
        var (ok, _) = await _bf.ExchangeMeritAsync("wx-m", 1);
        Assert.True(ok);
        var u = await _db.Players.FirstAsync(x => x.WxId == "wx-m");
        Assert.Equal(300, u.BattlefieldMerit);
        Assert.Equal(9999, u.SeasonBattlefieldMerit);
    }

    [Fact]
    public async Task MeritExchange_Insufficient_Fails()
    {
        _db.Players.Add(new PlayerEntity
        {
            WxId = "wx-f",
            Level = 100,
            BattlefieldMerit = 10,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync();
        var (ok, reply) = await _bf.ExchangeMeritAsync("wx-f", 2);
        Assert.False(ok);
        Assert.Contains("战功积分不足", reply);
    }

    [Fact]
    public async Task SeasonClaim_AppliesInherit()
    {
        var p = new PlayerEntity
        {
            WxId = "wx-s",
            Level = 100,
            BattlefieldRankId = 12,
            BattlefieldStage = 5,
            BattlefieldStars = 5,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        _db.Players.Add(p);
        await _db.SaveChangesAsync();
        var (ok, _) = await _bf.ClaimSeasonRewardAsync("wx-s");
        Assert.True(ok);
        var u = await _db.Players.FirstAsync(x => x.WxId == "wx-s");
        Assert.Equal(6, u.BattlefieldRankId);
        Assert.Equal(1, u.BattlefieldStage);
        Assert.Equal(1, u.BattlefieldStars);
    }
}
