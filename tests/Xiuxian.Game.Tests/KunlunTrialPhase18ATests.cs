using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Abstractions.Kunlun;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Battlefield;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Kunlun.Trial;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class KunlunTrialPhase18ATests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
    private KunlunTrialMatchStore _matchStore = null!;
    private KunlunTrialCombatStore _combatStore = null!;
    private KunlunTrialService _trial = null!;
    private IServiceScopeFactory _scopeFactory = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        Assert.True(_config.IsKunlunTrialActive);
        _matchStore = new KunlunTrialMatchStore();
        _combatStore = new KunlunTrialCombatStore();
        var services = new ServiceCollection();
        services.AddDbContext<XiuxianDbContext>(o => o.UseSqlite(_connection));
        services.AddLogging();
        _scopeFactory = services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
        _trial = new KunlunTrialService(_db, _config, _matchStore, _combatStore, _scopeFactory,
            NullLogger<KunlunTrialService>.Instance);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Match_DoesNotConsumeDailyEntry()
    {
        await SeedPlayerAsync("wx1");
        var (ok, _) = await _trial.StartMatchAsync("wx1", "1V1");
        Assert.True(ok);
        var aux = KunlunTrialStateHelper.Load(await _db.Players.FirstAsync(x => x.WxId == "wx1"));
        Assert.Equal(0, aux.DailyEntriesUsed);
    }

    [Fact]
    public async Task Enter_ConsumesDailyEntry_OnBattleStart()
    {
        await SeedPlayerAsync("wx1");
        Assert.True((await _trial.StartMatchAsync("wx1", "2V2")).Ok);
        Assert.True((await _trial.EnterTrialAsync("wx1")).Ok);
        Assert.Equal(1, KunlunTrialStateHelper.Load(await _db.Players.FirstAsync(x => x.WxId == "wx1")).DailyEntriesUsed);
    }

    [Fact]
    public async Task DailyLimit_BlocksEnter_NotMatch()
    {
        await SeedPlayerAsync("wx1");
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var aux = KunlunTrialStateHelper.Load(p);
        aux.DailyResetKey = KunlunTrialStateHelper.DailyKey(DateTimeOffset.UtcNow, _config.KunlunTrialRules.ResetHour);
        aux.DailyEntriesUsed = 3;
        KunlunTrialStateHelper.Save(p, aux);
        await _db.SaveChangesAsync();
        Assert.True((await _trial.StartMatchAsync("wx1", "2V2")).Ok);
        var (enterOk, reply) = await _trial.EnterTrialAsync("wx1");
        Assert.False(enterOk);
        Assert.Contains("次数", reply);
    }

    [Fact]
    public async Task Mode2V2_InstantAiRoster()
    {
        await SeedPlayerAsync("wx1");
        Assert.True((await _trial.StartMatchAsync("wx1", "2V2")).Ok);
        var pending = _matchStore.FindPendingByWxId("wx1");
        Assert.NotNull(pending);
        Assert.Equal(4, pending!.Roster.Count);
    }

    [Fact]
    public async Task Win_AddsStar()
    {
        await SeedPlayerAsync("wx1");
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var aux = KunlunTrialStateHelper.Load(p);
        aux.TrialRankId = 1;
        aux.TrialStars = 0;
        KunlunTrialStateHelper.Save(p, aux);
        await _db.SaveChangesAsync();
        var result = KunlunTrialRankProgression.ApplyBattleOutcome(aux, won: true, _config.KunlunTrialRanks, _config.KunlunTrialRules);
        Assert.Equal(1, result.StarDelta);
        Assert.Equal(1, aux.TrialStars);
    }

    [Fact]
    public async Task TrueDisciple_FrozenStars_AfterRewardClaimed()
    {
        await SeedPlayerAsync("wx1");
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var aux = KunlunTrialStateHelper.Load(p);
        aux.TrialRankId = 9;
        aux.MaxRankRewardClaimed = true;
        KunlunTrialStateHelper.Save(p, aux);
        var result = KunlunTrialRankProgression.ApplyBattleOutcome(aux, won: true, _config.KunlunTrialRanks, _config.KunlunTrialRules);
        Assert.Equal(0, result.StarDelta);
        Assert.True(KunlunTrialRankProgression.IsStarsFrozen(aux, _config.KunlunTrialRules));
    }

    [Fact]
    public async Task Mode1V1_AiFill_CanEnter()
    {
        await SeedPlayerAsync("wx1");
        Assert.True((await _trial.StartMatchAsync("wx1", "1V1")).Ok);
        _trial.TickMatchmaking(DateTimeOffset.UtcNow.AddSeconds(_config.KunlunTrialRules.MatchAiFillSeconds + 2));
        var pending = _matchStore.FindPendingByWxId("wx1");
        Assert.NotNull(pending);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var aux = KunlunTrialStateHelper.Load(p);
        if (string.IsNullOrEmpty(aux.MatchedTrialId))
        {
            aux.MatchedTrialId = pending!.TrialId;
            aux.QueuedTrialId = null;
            KunlunTrialStateHelper.Save(p, aux);
            await _db.SaveChangesAsync();
        }
        var (enterOk, reply) = await _trial.EnterTrialAsync("wx1");
        Assert.True(enterOk, reply);
        Assert.NotNull(_combatStore.GetCombatByWxId("wx1"));
    }

    [Fact]
    public async Task Mode3V3_InstantAiRoster_SixMembers()
    {
        await SeedPlayerAsync("wx1");
        Assert.True((await _trial.StartMatchAsync("wx1", "3V3")).Ok);
        var pending = _matchStore.FindPendingByWxId("wx1");
        Assert.NotNull(pending);
        Assert.Equal(6, pending!.Roster.Count);
        Assert.True((await _trial.EnterTrialAsync("wx1")).Ok);
    }

    [Fact]
    public void DefaultConfig_EnablesAllThreeModes()
    {
        var modes = _config.KunlunTrialRules.ResolveEnabledModes();
        Assert.Contains("1V1", modes);
        Assert.Contains("2V2", modes);
        Assert.Contains("3V3", modes);
        Assert.False(_config.KunlunTrialRules.TrialMerit.Enabled);
    }

    [Fact]
    public void DisabledMode_ReturnsNotOpen()
    {
        var rules = new KunlunTrialRulesConfigFile { EnabledModes = ["1V1"], DefaultMode = "1V1" };
        Assert.False(KunlunTrialModeHelper.IsModeEnabled(rules, "2V2"));
    }

    [Fact]
    public async Task Lose_SubtractsStar_DoesNotTouchMerit()
    {
        await SeedPlayerAsync("wx1");
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var aux = KunlunTrialStateHelper.Load(p);
        aux.TrialRankId = 2;
        aux.TrialStars = 2;
        aux.DebugTrialMerit = 5;
        KunlunTrialStateHelper.Save(p, aux);
        var result = KunlunTrialRankProgression.ApplyBattleOutcome(aux, won: false, _config.KunlunTrialRanks, _config.KunlunTrialRules);
        Assert.Equal(-1, result.StarDelta);
        Assert.Equal(1, aux.TrialStars);
        Assert.Equal(5, aux.DebugTrialMerit);
    }

    [Fact]
    public async Task Win_DoesNotChangeDebugMerit()
    {
        await SeedPlayerAsync("wx1");
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var aux = KunlunTrialStateHelper.Load(p);
        aux.DebugTrialMerit = 7;
        KunlunTrialStateHelper.Save(p, aux);
        KunlunTrialRankProgression.ApplyBattleOutcome(aux, won: true, _config.KunlunTrialRanks, _config.KunlunTrialRules);
        Assert.Equal(7, aux.DebugTrialMerit);
    }

    [Fact]
    public async Task AfkBan_DoesNotChangeDebugMerit()
    {
        await SeedPlayerAsync("wx1");
        var aux = KunlunTrialStateHelper.Load(await _db.Players.FirstAsync(x => x.WxId == "wx1"));
        aux.DebugTrialMerit = 3;
        KunlunTrialRankProgression.ApplyAfkBan(aux, _config.KunlunTrialRules, DateTimeOffset.UtcNow);
        Assert.Equal(3, aux.DebugTrialMerit);
        Assert.NotNull(aux.BannedUntil);
    }

    [Fact]
    public async Task TrueDisciple_GrantsXianqiOnce()
    {
        await SeedPlayerAsync("wx1");
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var aux = KunlunTrialStateHelper.Load(p);
        aux.TrialRankId = 9;
        var line = KunlunTrialRankProgression.GrantTrueDiscipleReward(p, aux, _config.KunlunTrialRules);
        Assert.Contains("xianqi", line, StringComparison.OrdinalIgnoreCase);
        Assert.True(aux.MaxRankRewardClaimed);
        var inv = InventoryHelper.Parse(p.InventoryJson);
        Assert.True(InventoryHelper.Get(inv, "xianqi") >= 5);
        var line2 = KunlunTrialRankProgression.GrantTrueDiscipleReward(p, aux, _config.KunlunTrialRules);
        Assert.Equal("", line2);
    }

    [Fact]
    public async Task GmUnlimited_BypassesDailyLimit()
    {
        await SeedPlayerAsync("wx1");
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var aux = KunlunTrialStateHelper.Load(p);
        aux.DailyEntriesUsed = 3;
        aux.GmTrialUnlimited = true;
        KunlunTrialStateHelper.Save(p, aux);
        await _db.SaveChangesAsync();
        Assert.True((await _trial.StartMatchAsync("wx1", "2V2")).Ok);
        Assert.True((await _trial.EnterTrialAsync("wx1")).Ok);
    }

    [Fact]
    public async Task RuntimeRecovery_RefundsUnfinishedEntry()
    {
        await SeedPlayerAsync("wx1");
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var aux = KunlunTrialStateHelper.Load(p);
        aux.ActiveTrialId = "stale";
        aux.EntryConsumed = true;
        aux.DailyEntriesUsed = 1;
        KunlunTrialStateHelper.Save(p, aux);
        await _db.SaveChangesAsync();
        var n = await KunlunTrialRuntimeRecovery.RecoverPlayersAsync(_db, _combatStore, _config, default);
        Assert.Equal(1, n);
        aux = KunlunTrialStateHelper.Load(await _db.Players.FirstAsync(x => x.WxId == "wx1"));
        Assert.Null(aux.ActiveTrialId);
        Assert.Equal(0, aux.DailyEntriesUsed);
    }

    private async Task SeedPlayerAsync(string wxId)
    {
        _db.Players.Add(new PlayerEntity
        {
            WxId = wxId,
            NickName = "测试",
            Level = 100,
            RealmName = "觉醒境",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync();
    }
}

public sealed class KunlunTrialCombatPhase18ATests
{
    [Fact]
    public void A_Parse_WorksForTrialInput() =>
        Assert.True(BattlefieldCombatActionParser.TryParse("A#1", out _));
}

public sealed class KunlunTrialGmPhase18ATests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private KunlunTrialGmOps _gm = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        _db = new XiuxianDbContext(new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options);
        await _db.Database.EnsureCreatedAsync();
        var config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await config.LoadAsync();
        _gm = new KunlunTrialGmOps(_db, config);
        _db.Players.AddRange(
            new PlayerEntity { WxId = "gm", Level = 1, RealmName = "觉醒境", PlayerFlagsJson = """{"isGm":true}""", CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow },
            new PlayerEntity { WxId = "p1", Level = 1, RealmName = "觉醒境", CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow });
        await _db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task GmDebugMerit_And_Unlimited()
    {
        Assert.True((await _gm.ConfigureMeritAsync("gm", "p1", "设置", 40, default)).Ok);
        Assert.True((await _gm.ConfigureEntriesAsync("gm", "p1", "无限", 0, default)).Ok);
        var aux = KunlunTrialStateHelper.Load(await _db.Players.FirstAsync(x => x.WxId == "p1"));
        Assert.Equal(40, aux.DebugTrialMerit);
        Assert.True(aux.GmTrialUnlimited);
    }
}

public sealed class KunlunTrialConfigValidationTests
{
    [Fact]
    public void ConfigFiles_ExistAndActive()
    {
        var root = RepoPaths.FindGameConfigDir();
        foreach (var f in new[] { "kunlun_trial_ranks.json", "kunlun_trial_rules.json" })
        {
            var text = File.ReadAllText(Path.Combine(root, f));
            Assert.Contains("\"active\"", text, StringComparison.OrdinalIgnoreCase);
        }
        var rules = File.ReadAllText(Path.Combine(root, "kunlun_trial_rules.json"));
        Assert.Contains("\"enabled\": false", rules);
        Assert.Contains("xianqi", rules);
        Assert.Contains("1V1", rules);
        Assert.Contains("2V2", rules);
        Assert.Contains("3V3", rules);
    }

    [Fact]
    public async Task Rules_TrialMeritMustBeDisabled()
    {
        var config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await config.LoadAsync();
        Assert.False(config.KunlunTrialRules.TrialMerit.Enabled);
    }
}

public sealed class KunlunTrialAIsolationPhase18ATests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        _db = new XiuxianDbContext(new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options);
        await _db.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task DualActiveTrialAndBattlefield_ReturnsAmbiguousError()
    {
        _db.Players.Add(new PlayerEntity
        {
            WxId = "wx1",
            Level = 100,
            RealmName = "觉醒境",
            KunlunTrialJson = """{"activeTrialId":"t1","combatLocked":true}""",
            BattlefieldJson = """{"activeCombatId":"c1","combatLocked":true}""",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync();
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var block = KunlunTrialActivityGuard.CheckAmbiguousDualActivity(p);
        Assert.True(block.Blocked);
        Assert.Contains("GM", block.Message);
    }

}

public sealed class KunlunTrialIsolationTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private KunlunTrialCombatStore _trialCombat = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        _db = new XiuxianDbContext(new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options);
        await _db.Database.EnsureCreatedAsync();
        _trialCombat = new KunlunTrialCombatStore();
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task BattlefieldBlocked_WhenTrialQueued()
    {
        _db.Players.Add(new PlayerEntity
        {
            WxId = "wx1",
            Level = 100,
            RealmName = "觉醒境",
            KunlunTrialJson = """{"matchedTrialId":"t1","trialMode":"1V1"}""",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync();
        var block = await KunlunTrialActivityGuard.CheckCanStartBattlefieldAsync(_db, _trialCombat, "wx1");
        Assert.True(block.Blocked);
    }
}
