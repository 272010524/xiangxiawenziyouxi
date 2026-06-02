using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Abstractions.Kunlun;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Battlefield;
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
    public async Task DailyLimit_IsThree()
    {
        await SeedPlayerAsync("wx1");
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var aux = KunlunTrialStateHelper.Load(p);
        aux.DailyResetKey = KunlunTrialStateHelper.DailyKey(DateTimeOffset.UtcNow, _config.KunlunTrialRules.ResetHour);
        aux.DailyEntriesUsed = 3;
        KunlunTrialStateHelper.Save(p, aux);
        await _db.SaveChangesAsync();
        var (ok, _) = await _trial.StartMatchAsync("wx1", "1v1");
        Assert.False(ok);
    }

    [Fact]
    public async Task Match_AiFill_Enter_ConsumesEntry()
    {
        await SeedPlayerAsync("wx1");
        var (ok, _) = await _trial.StartMatchAsync("wx1", "1v1");
        Assert.True(ok);
        var p0 = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var queuedAt = KunlunTrialStateHelper.Load(p0).QueuedAtUtc ?? DateTimeOffset.UtcNow;
        _trial.TickMatchmaking(queuedAt.AddSeconds(_config.KunlunTrialRules.MatchAiFillSeconds + 1));
        Assert.NotNull(_matchStore.FindPendingByWxId("wx1"));
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        await _db.Entry(p).ReloadAsync();
        Assert.NotNull(KunlunTrialStateHelper.Load(p).MatchedTrialId);
        var (enterOk, _) = await _trial.EnterTrialAsync("wx1");
        Assert.True(enterOk);
        Assert.Equal(1, KunlunTrialStateHelper.Load(await _db.Players.FirstAsync(x => x.WxId == "wx1")).DailyEntriesUsed);
    }

    [Fact]
    public async Task RuntimeRecovery_ClearsActiveTrial()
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
    public async Task GmMerit_And_Unlimited()
    {
        Assert.True((await _gm.ConfigureMeritAsync("gm", "p1", "设置", 40, default)).Ok);
        Assert.True((await _gm.ConfigureEntriesAsync("gm", "p1", "无限", 0, default)).Ok);
        var aux = KunlunTrialStateHelper.Load(await _db.Players.FirstAsync(x => x.WxId == "p1"));
        Assert.Equal(40, aux.TrialMerit);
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
    }
}
