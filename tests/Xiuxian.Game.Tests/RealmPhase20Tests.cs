using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;
using Xiuxian.Game.Abstractions.Daily;
using Xiuxian.Game.Abstractions.Endgame;
using Xiuxian.Game.Abstractions.RunRing;
using Xiuxian.Game.Abstractions.Social;
using Xiuxian.Game.Abstractions.SpiritVein;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class RealmPhase20Tests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
    private PlayerService _players = null!;
    private RealmAscensionService _realm = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        Assert.True(_config.IsRealmAscensionActive);
        _realm = new RealmAscensionService(_db, _config);
        _players = RealmTestServices.CreatePlayerService(_db, _config);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Theory]
    [InlineData(1, "觉醒前期一阶")]
    [InlineData(10, "觉醒前期十阶")]
    [InlineData(11, "觉醒中期一阶")]
    [InlineData(30, "觉醒后期十阶")]
    [InlineData(165, "天仙境")]
    [InlineData(281, "神.体衰")]
    [InlineData(330, "神.魂衰")]
    public void Display_ResolvesExpectedSubstrings(int level, string fragment)
    {
        var text = RealmDisplayResolver.Resolve(_config, level, null);
        Assert.Contains(fragment, text);
        Assert.Contains($"Lv.{level}", text);
    }

    [Fact]
    public void Bonus_Level330_Is15Percent()
    {
        Assert.Equal(15.0, RealmBonusCalculator.GetTotalBonusPercent(_config, 330), 2);
    }

    [Fact]
    public void Bonus_Level290_Is1Percent()
    {
        Assert.Equal(1.0, RealmBonusCalculator.GetTotalBonusPercent(_config, 290), 2);
    }

    [Theory]
    [InlineData(1, 500)]
    [InlineData(50, 82_856)]
    [InlineData(120, 2_103_937)]
    [InlineData(210, 140_715_769)]
    [InlineData(211, 150_000_000)]
    [InlineData(281, 250_000_000)]
    [InlineData(361, 500_000_000)]
    public void Exp_CustomerReferenceLevels(int level, long expected)
    {
        Assert.Equal(expected, _config.GetExpToNext(level));
    }

    [Fact]
    public void Costs_Level281_RequiresXianqi1()
    {
        var costs = RealmAscensionHelper.GetCostsToReachLevel(_config, 281);
        Assert.Contains(costs, c => c.ItemKey == RealmItemKeys.XianQi && c.Count == 1);
    }

    [Fact]
    public void Costs_Level291_RequiresXianqi2()
    {
        var costs = RealmAscensionHelper.GetCostsToReachLevel(_config, 291);
        Assert.Contains(costs, c => c.ItemKey == RealmItemKeys.XianQi && c.Count == 2);
    }

    [Fact]
    public async Task LevelUp_Below281_NoMaterials()
    {
        var p = await SeedPlayerAsync(100);
        p.Cultivation = _config.GetExpToNext(100) + 1;
        await _db.SaveChangesAsync();
        var (ok, _) = await _players.TryLevelUpAsync(p.WxId);
        Assert.True(ok);
    }

    [Fact]
    public async Task LevelUp_281_MissingMaterials_KeepsExp()
    {
        var p = await SeedPlayerAsync(281);
        p.Cultivation = _config.GetExpToNext(281) + 1000;
        await _db.SaveChangesAsync();
        var cultBefore = p.Cultivation;
        var (ok, reply) = await _players.TryLevelUpAsync(p.WxId);
        Assert.False(ok);
        Assert.Contains("仙气", reply ?? "");
        var u = await _db.Players.FirstAsync(x => x.WxId == p.WxId);
        Assert.Equal(281, u.Level);
        Assert.Equal(cultBefore, u.Cultivation);
    }

    [Fact]
    public async Task AncestorChoice_Creator_Succeeds()
    {
        var p = await SeedPlayerAsync(360, """{"xianqi":10,"dao_guo_fragment":10,"shenge":6}""");
        p.Cultivation = _config.GetExpToNext(360) + 1;
        var flags = PlayerFlagsHelper.Load(p);
        flags.PendingAncestorChoice = true;
        flags.BasicRootChosen = true;
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();

        var (ok, reply) = await _realm.ChooseAncestorAsync(p.WxId, "创世祖神");
        Assert.True(ok);
        var u = await _db.Players.FirstAsync(x => x.WxId == p.WxId);
        Assert.Equal(361, u.Level);
        Assert.Contains("创世祖神", u.RealmName);
        var f = PlayerFlagsHelper.Load(u);
        Assert.Equal(RealmItemKeys.AncestorPathCreator, f.RealmBranch);
        Assert.True(InventoryHelper.Get(InventoryHelper.Parse(u.InventoryJson), RealmItemKeys.CreationOrigin) >= 1);
    }

    [Fact]
    public void AncestorStats_Level365_AddsFlatBonuses()
    {
        var p = new PlayerEntity
        {
            WxId = "wx-ancestor-stats",
            Level = 365,
            PotConstitution = 10,
            PotStrength = 10,
            PotEndurance = 10,
            PotAgility = 10,
            PlayerFlagsJson = JsonSerializer.Serialize(new PlayerFlagsState
            {
                RealmBranch = RealmItemKeys.AncestorPathCreator
            })
        };
        var (hp, atk, _, hit, _, _, _) = AttributeCalculator.CalcCombatStats(p, _config);
        var plain = new PlayerEntity
        {
            WxId = "wx-plain",
            Level = 365,
            PotConstitution = 10,
            PotStrength = 10,
            PotEndurance = 10,
            PotAgility = 10
        };
        var (hp0, atk0, _, hit0, _, _, _) = AttributeCalculator.CalcCombatStats(plain, _config);
        Assert.True(hp > hp0);
        Assert.True(atk > atk0);
        Assert.True(hit > hit0);
    }

    private async Task<PlayerEntity> SeedPlayerAsync(int level, string? inventory = null)
    {
        var p = new PlayerEntity
        {
            WxId = $"wx-{level}-{Guid.NewGuid():N}",
            NickName = "测试",
            Level = level,
            RealmName = "测试",
            Cultivation = 0,
            InventoryJson = inventory ?? "{}",
            PlayerFlagsJson = JsonSerializer.Serialize(new PlayerFlagsState { BasicRootChosen = true }),
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        _db.Players.Add(p);
        await _db.SaveChangesAsync();
        return p;
    }
}

internal static class RealmTestServices
{
    public static PlayerService CreatePlayerService(XiuxianDbContext db, GameConfigStore config) =>
        new(db, config, new StubDaily(), new StubSpiritVein(), new StubEndgame(), new StubRunRing(), new StubCharm());

    private sealed class StubDaily : IDailyService
    {
        public Task<string> ShowDailyAsync(string wxId, CancellationToken ct = default) => Task.FromResult("");
        public Task<string> ShowReminderAsync(string wxId, CancellationToken ct = default) => Task.FromResult("");
        public Task<(bool Ok, string Reply)> ClaimMilestonesAsync(string wxId, CancellationToken ct = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> SignInAsync(string wxId, CancellationToken ct = default) => Task.FromResult((false, ""));
        public Task RecordTaskAsync(string wxId, string taskKey, int count = 1, CancellationToken ct = default) => Task.CompletedTask;
        public Task<string?> BuildReminderBroadcastAsync(CancellationToken ct = default) => Task.FromResult<string?>(null);
    }

    private sealed class StubSpiritVein : ISpiritVeinService
    {
        public Task<string> ShowSpiritVeinAsync(string wxId, CancellationToken ct = default) => Task.FromResult("");
        public Task<(bool Ok, string Reply)> ContendSlotAsync(string wxId, int slotIndex, CancellationToken ct = default) => Task.FromResult((false, ""));
        public Task<string> LeaderboardAsync(string wxId, CancellationToken ct = default) => Task.FromResult("");
        public Task<int> GetPlayerAfkBonusPercentAsync(string wxId, CancellationToken ct = default) => Task.FromResult(0);
    }

    private sealed class StubEndgame : IEndgameService
    {
        public Task<int> GetMaxLevelAsync(string wxId, CancellationToken ct = default) => Task.FromResult(int.MaxValue);
        public Task<string> ShowAscensionAsync(string wxId, CancellationToken ct = default) => Task.FromResult("");
        public Task<(bool Ok, string Reply)> BreakthroughAsync(string wxId, string stageKey, CancellationToken ct = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> ChoosePathAsync(string wxId, string pathLabel, CancellationToken ct = default) => Task.FromResult((false, ""));
        public Task<string?> GetLevelCapMessageAsync(string wxId, CancellationToken ct = default) => Task.FromResult<string?>(null);
    }

    private sealed class StubRunRing : IRunRingService
    {
        public Task<string> ShowRunRingAsync(string wxId, CancellationToken ct = default) => Task.FromResult("");
        public Task<(bool Ok, string Reply)> SubmitRunRingAsync(string wxId, CancellationToken ct = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> SubmitEquipmentForRunRingAsync(string wxId, int bagId, CancellationToken ct = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> SkipRunRingAsync(string wxId, CancellationToken ct = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> ResetRunRingAsync(string wxId, CancellationToken ct = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> AdminClearRunRingAsync(string wxId, CancellationToken ct = default) => Task.FromResult((false, ""));
        public Task RecordLilianMinutesAsync(string wxId, int minutes, CancellationToken ct = default) => Task.CompletedTask;
        public Task RecordExploreAsync(string wxId, CancellationToken ct = default) => Task.CompletedTask;
        public Task RecordAlchemyAsync(string wxId, CancellationToken ct = default) => Task.CompletedTask;
        public Task RecordForgeAsync(string wxId, CancellationToken ct = default) => Task.CompletedTask;
        public Task RecordDungeonClearAsync(string wxId, CancellationToken ct = default) => Task.CompletedTask;
        public Task RecordRefineAsync(string wxId, CancellationToken ct = default) => Task.CompletedTask;
        public Task<(bool Ok, string Reply)> RecordDisturbAsync(string wxId, string? targetWxId, CancellationToken ct = default) =>
            Task.FromResult((false, ""));
    }

    private sealed class StubCharm : ICharmService
    {
        public Task<string> ShowMyCharmAsync(string wxId, CancellationToken ct = default) => Task.FromResult("");
        public Task<string> ShowLeaderboardAsync(CancellationToken ct = default) => Task.FromResult("");
        public Task<(bool Ok, string Reply)> GiveFlowersAsync(string wxId, long targetUid, int count, CancellationToken ct = default) => Task.FromResult((false, ""));
        public Task<int> GetCultivationBonusPercentAsync(string wxId, CancellationToken ct = default) => Task.FromResult(0);
        public Task ProcessWeeklyTickAsync(CancellationToken ct = default) => Task.CompletedTask;
    }
}
