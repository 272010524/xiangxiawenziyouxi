using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Abstractions.Battlefield;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Battlefield;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Gm;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class BattlefieldSchedulePhase22CTests
{
    private static (BattlefieldScheduleConfig Cfg, TimeZoneInfo Tz) Ctx()
    {
        var cfg = new BattlefieldScheduleConfig { FirstBattleMinutesAfterOpen = 15 };
        return (cfg, BattlefieldSchedule.ResolveTimeZone(cfg));
    }

    private static string SlotAt(DateTime local)
    {
        var (cfg, tz) = Ctx();
        var utc = BattlefieldSchedule.ToUtc(local, tz);
        return BattlefieldSchedule.ResolveRegistrationSlot(utc, cfg, tz)!.SlotKey;
    }

    [Theory]
    [InlineData(10, 0, "10:15")]
    [InlineData(10, 12, "10:15")]
    [InlineData(10, 13, "10:30")]
    public void Schedule_RegistrationSlot(int hour, int minute, string expectTime)
    {
        Assert.Contains(expectTime, SlotAt(new DateTime(2026, 6, 1, hour, minute, 0)));
    }

    [Fact]
    public void Schedule_RematchAfterCancel_StillCurrentSlot()
    {
        Assert.Contains("10:15", SlotAt(new DateTime(2026, 6, 1, 10, 5, 0)));
        Assert.Contains("10:15", SlotAt(new DateTime(2026, 6, 1, 10, 12, 0)));
    }
}

public sealed class LevelGrowthPhase22CTests : IAsyncLifetime
{
    private GameConfigStore _config = null!;

    public async Task InitializeAsync()
    {
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [InlineData(5, 10, 2, 2)]
    [InlineData(45, 20, 4, 4)]
    [InlineData(75, 30, 6, 6)]
    [InlineData(100, 40, 8, 8)]
    [InlineData(300, 120, 50, 50)]
    [InlineData(365, 200, 100, 100)]
    public void Band_GrowthValues(int level, int hp, int atk, int def)
    {
        var p = NewPlayer(level: 1);
        var flags = PlayerFlagsHelper.Load(p);
        LevelGrowthService.EnsureBaseline(flags, 1);
        var g = LevelGrowthService.ApplyForLevel(_config, p, flags, level);
        Assert.Equal(hp, g.Hp);
        Assert.Equal(atk, g.Attack);
        Assert.Equal(def, g.Defense);
    }

    [Fact]
    public void Growth_EntersCombatPower()
    {
        var p = NewPlayer(10);
        var flags = PlayerFlagsHelper.Load(p);
        LevelGrowthService.EnsureBaseline(flags, 10);
        var before = AttributeCalculator.CalcCombatStats(p, _config);
        LevelGrowthService.ApplyForLevel(_config, p, flags, 11);
        PlayerFlagsHelper.Save(p, flags);
        var after = AttributeCalculator.CalcCombatStats(p, _config);
        Assert.True(after.Atk > before.Atk);
    }

    private static PlayerEntity NewPlayer(int level = 50) => new()
    {
        WxId = "lg" + level,
        Level = level,
        PotConstitution = 10,
        PotStrength = 10,
        PotEndurance = 10,
        PotAgility = 10,
        PlayerFlagsJson = "{}",
    };
}

public sealed class GmBattlefieldPhase22CTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
    private GmOpsService _gm = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        _gm = new GmOpsService(_db, _config, new FakeAdmin(), new FakeEndgame(), NullLogger<GmOpsService>.Instance);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task GmBattlefieldRank_RejectsNonGm()
    {
        await SeedPlayer("u1", isGm: false);
        var (ok, _) = await _gm.SetBattlefieldRankAsync("u1", "自己", "1", null, null);
        Assert.False(ok);
    }

    [Fact]
    public async Task GmBattlefieldRank_SetsHuwei()
    {
        await SeedGm("gm1");
        await SeedPlayer("p1");
        var (ok, msg) = await _gm.SetBattlefieldRankAsync("gm1", "p1", "虎威神将", 3, 4);
        Assert.True(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "p1");
        Assert.Equal(12, p.BattlefieldRankId);
        Assert.Equal(3, p.BattlefieldStage);
        Assert.Equal(4, p.BattlefieldStars);
    }

    [Fact]
    public async Task GmWeeklyUnlimited_AllowsRepeatClaim()
    {
        await SeedGm("gm2");
        await SeedPlayer("p2", rankId: 3, stars: 2);
        await _gm.ConfigureBattlefieldRewardTestAsync("gm2", "p2", "周奖励", "无限");
        var svc = new BattlefieldService(_db, _config);
        var (ok1, _) = await svc.ClaimWeeklyRewardAsync("p2");
        var (ok2, _) = await svc.ClaimWeeklyRewardAsync("p2");
        Assert.True(ok1);
        Assert.True(ok2);
    }

    private async Task SeedGm(string wx) => await SeedPlayer(wx, isGm: true);

    private async Task SeedPlayer(string wx, bool isGm = false, int rankId = 1, int stars = 1)
    {
        var flags = new PlayerFlagsState { IsGm = isGm, BasicRootChosen = true };
        _db.Players.Add(new PlayerEntity
        {
            WxId = wx,
            NickName = wx,
            BattlefieldRankId = rankId,
            BattlefieldStars = stars,
            BattlefieldStage = 1,
            PlayerFlagsJson = System.Text.Json.JsonSerializer.Serialize(flags),
            BattlefieldJson = "{}",
        });
        await _db.SaveChangesAsync();
    }

    private sealed class FakeAdmin : Xiuxian.Game.Abstractions.Admin.IPlayerAdminService
    {
        public Task<IReadOnlyList<Xiuxian.Game.Abstractions.Admin.PlayerMemberDto>> ListMembersAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Xiuxian.Game.Abstractions.Admin.PlayerMemberDto>>([]);
        public Task<int> CountPlayersAsync(CancellationToken ct = default) => Task.FromResult(0);
        public Task<Xiuxian.Game.Abstractions.Admin.PagedMembersResult> ListMembersPagedAsync(
            Xiuxian.Game.Abstractions.Admin.PagedMembersQuery q, CancellationToken ct = default) =>
            Task.FromResult(new Xiuxian.Game.Abstractions.Admin.PagedMembersResult([], 0, 1, 20));
        public Task<Xiuxian.Game.Abstractions.Admin.PlayerMemberDto?> GetMemberAsync(string wxId, CancellationToken ct = default) =>
            Task.FromResult<Xiuxian.Game.Abstractions.Admin.PlayerMemberDto?>(null);
        public Task<(bool Ok, string Message)> SetGmAsync(string wxId, bool isGm, CancellationToken ct = default) =>
            Task.FromResult((true, "ok"));
        public Task<(bool Ok, string Message)> SetLevelAsync(string wxId, int level, CancellationToken ct = default) =>
            Task.FromResult((true, "ok"));
        public Task<(bool Ok, string Message)> GrantItemAsync(string wxId, string key, int count, CancellationToken ct = default) =>
            Task.FromResult((true, "ok"));
        public Task<(bool Ok, string Message)> GrantAllItemsAsync(string wxId, int count, CancellationToken ct = default) =>
            Task.FromResult((true, "ok"));
        public Task<(bool Ok, string Message)> AddSpiritStonesAsync(string wxId, long amount, CancellationToken ct = default) =>
            Task.FromResult((true, "ok"));
        public Task<(bool Ok, string Message)> AddCultivationAsync(string wxId, long amount, CancellationToken ct = default) =>
            Task.FromResult((true, "ok"));
        public Task<(bool Ok, string Message)> ClearAllGameDataAsync(CancellationToken ct = default) =>
            Task.FromResult((true, "ok"));
        public Task<(bool Ok, string Message)> UpdateProfileAsync(
            Xiuxian.Game.Abstractions.Admin.PlayerProfileEditDto edit, CancellationToken ct = default) =>
            Task.FromResult((true, "ok"));
        public IReadOnlyList<(string Key, string Name)> GetAllItemDefinitions() => [];
    }

    private sealed class FakeEndgame : Xiuxian.Game.Abstractions.Endgame.IEndgameService
    {
        public Task<int> GetMaxLevelAsync(string wxId, CancellationToken ct = default) => Task.FromResult(400);
        public Task<string?> GetLevelCapMessageAsync(string wxId, CancellationToken ct = default) => Task.FromResult<string?>(null);
        public Task<string> ShowAscensionAsync(string wxId, CancellationToken ct = default) => Task.FromResult("");
        public Task<(bool Ok, string Reply)> BreakthroughAsync(string wxId, string stageKey, CancellationToken ct = default) =>
            Task.FromResult((true, "ok"));
        public Task<(bool Ok, string Reply)> ChoosePathAsync(string wxId, string pathLabel, CancellationToken ct = default) =>
            Task.FromResult((true, "ok"));
    }
}

public sealed class GmCommandDocsPhase22CTests
{
    [Fact]
    public void GmCommandDoc_ExistsAndListsNewCommands()
    {
        var path = Path.Combine(RepoPaths.FindRepoRoot(), "docs", "GM指令总表.md");
        Assert.True(File.Exists(path));
        var text = File.ReadAllText(path);
        Assert.Contains("GM战场段位", text);
        Assert.Contains("GM战场奖励", text);
        Assert.Contains("GM升级", text);
    }
}
