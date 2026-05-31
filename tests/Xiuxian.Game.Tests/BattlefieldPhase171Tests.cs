using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Abstractions.Battlefield;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Battlefield;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class BattlefieldPhase171Tests
{
    [Fact]
    public async Task StartupRecovery_ClearsCombatLocked_AndRefundsEntry()
    {
        await using var fx = await CombatFixture.CreateAsync();
        var weekKey = BattlefieldStateHelper.MondayWeekKey(DateTimeOffset.UtcNow);
        var p = new PlayerEntity
        {
            WxId = "wx-rec",
            Level = 100,
            BattlefieldJson =
                $$"""{"combatLocked":true,"activeCombatId":"gone","entryConsumed":true,"weeklyEntriesUsed":5,"weeklyEntriesResetKey":"{{weekKey}}"}""",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        fx.Db.Players.Add(p);
        await fx.Db.SaveChangesAsync();
        var n = await BattlefieldRuntimeRecovery.RecoverPlayersAsync(
            fx.Db, fx.CombatStore, fx.Config, CancellationToken.None);
        Assert.Equal(1, n);
        var aux = BattlefieldStateHelper.LoadAux(await fx.Db.Players.FirstAsync(x => x.WxId == "wx-rec"));
        Assert.False(aux.CombatLocked);
        Assert.Null(aux.ActiveCombatId);
        Assert.Equal(4, aux.WeeklyEntriesUsed);
        Assert.False(aux.EntryConsumed);
    }

    [Fact]
    public async Task StartupRecovery_DoesNotTouchSettledRecords()
    {
        await using var fx = await CombatFixture.CreateAsync();
        var aux = new BattlefieldAuxState
        {
            Records = [new BattlefieldRecordEntry { At = DateTimeOffset.UtcNow, Summary = "胜 积分+10" }]
        };
        var p = new PlayerEntity
        {
            WxId = "wx-rec2",
            Level = 100,
            BattlefieldJson = System.Text.Json.JsonSerializer.Serialize(aux),
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        fx.Db.Players.Add(p);
        await fx.Db.SaveChangesAsync();
        await BattlefieldRuntimeRecovery.RecoverPlayersAsync(fx.Db, fx.CombatStore, fx.Config, CancellationToken.None);
        var loaded = BattlefieldStateHelper.LoadAux(await fx.Db.Players.FirstAsync(x => x.WxId == "wx-rec2"));
        Assert.Single(loaded.Records);
    }

    [Fact]
    public async Task NonCombat_A_ReturnsNotHandled()
    {
        await using var fx = await CombatFixture.CreateAsync();
        var (h, r) = await fx.Combat.TryHandleCombatInputAsync("wx-x", "A");
        Assert.False(h);
        Assert.Null(r);
    }

    [Fact]
    public async Task Dead_CannotAttack_UntilReviveAndMove()
    {
        await using var fx = await CombatFixture.CreateAsync();
        var c = fx.CreateCombat("wx-a", "wx-b");
        var a = c.Participants.First(x => x.WxId == "wx-a");
        a.Phase = BattlefieldParticipantPhase.Alive;
        a.EnteredBattleAt = fx.Clock.UtcNow;
        a.Hp = 0;
        a.Phase = BattlefieldParticipantPhase.Dead;
        var (h, r) = await fx.Combat.TryHandleCombatInputAsync("wx-a", "A#2");
        Assert.True(h);
        Assert.Contains("死亡", r);
        var (ok, rev) = await fx.Combat.ReviveAsync("wx-a");
        Assert.True(ok);
        Assert.Contains("复活成功", rev);
        a.Hp = a.MaxHp;
        a.Phase = BattlefieldParticipantPhase.Prepare;
        var (h2, r2) = await fx.Combat.TryHandleCombatInputAsync("wx-a", "A");
        Assert.False(h2);
    }

    [Fact]
    public async Task Revive_ThenMove_ThenAttack()
    {
        await using var fx = await CombatFixture.CreateAsync();
        var c = fx.CreateCombat("wx-a", "wx-b");
        var a = c.Participants.First(x => x.WxId == "wx-a");
        a.Phase = BattlefieldParticipantPhase.Dead;
        a.Hp = 0;
        await fx.Combat.ReviveAsync("wx-a");
        a.Phase = BattlefieldParticipantPhase.Prepare;
        a.ReviveEndsAt = null;
        await fx.Combat.MoveBattlefieldAsync("wx-a");
        fx.AdvanceMove(c, "wx-a", pendingInvincible: true);
        var (h, _) = await fx.Combat.TryHandleCombatInputAsync("wx-a", "A");
        Assert.True(h);
        Assert.Null(a.InvincibleUntil);
    }

    [Fact]
    public async Task Invincible_BlocksDamage_OnTarget()
    {
        await using var fx = await CombatFixture.CreateAsync();
        var c = fx.CreateCombat("wx-a", "wx-b");
        var a = c.Participants.First(x => x.WxId == "wx-a");
        var b = c.Participants.First(x => x.WxId == "wx-b");
        fx.AdvanceMove(c, "wx-a");
        a.Phase = BattlefieldParticipantPhase.Alive;
        a.EnteredBattleAt = fx.Clock.UtcNow;
        b.Phase = BattlefieldParticipantPhase.Alive;
        b.EnteredBattleAt = fx.Clock.UtcNow;
        b.InvincibleUntil = fx.Clock.UtcNow.AddSeconds(10);
        var hpBefore = b.Hp;
        await fx.Combat.TryHandleCombatInputAsync("wx-a", "A");
        Assert.Equal(hpBefore, b.Hp);
    }

    [Fact]
    public async Task Afk_ManualAttack_ReturnsHostedMessage()
    {
        await using var fx = await CombatFixture.CreateAsync();
        var c = fx.CreateCombat("wx-a", "wx-b");
        var a = c.Participants.First(x => x.WxId == "wx-a");
        a.Phase = BattlefieldParticipantPhase.AfkControlled;
        var (h, r) = await fx.Combat.TryHandleCombatInputAsync("wx-a", "A#2");
        Assert.True(h);
        Assert.Contains("托管", r);
    }

    [Fact]
    public async Task Afk_OnlyStrikesOnce_OnSettlement()
    {
        await using var fx = await CombatFixture.CreateAsync();
        var c = fx.CreateCombat("wx-a", "wx-b", meritA: 1000);
        var a = c.Participants.First(x => x.WxId == "wx-a");
        a.AfkStrikeApplied = true;
        c.Outcome = BattlefieldCombatOutcome.TeamBWins;
        await fx.Combat.SettleCombatForTestsAsync(c);
        var p = await fx.Db.Players.FirstAsync(x => x.WxId == "wx-a");
        var aux = BattlefieldStateHelper.LoadAux(p);
        Assert.Equal(1, aux.AfkCount);
        Assert.Equal(800, p.BattlefieldMerit);
    }

    [Fact]
    public void Report_UsesZhengfa_NotZhenfa()
    {
        var line = new BattlefieldCombatSettlementLine
        {
            Won = true,
            MeritBase = 150,
            MeritTotal = 150,
            OutputShare = 0.5,
            TankShare = 0.5
        };
        var text = BattlefieldCombatReportBuilder.Build(line, "【征伐战场·胜】");
        Assert.Contains("征伐战场", text);
        Assert.DoesNotContain("阵法战场", text);
        Assert.DoesNotContain("三局二胜", text);
    }

    [Fact]
    public async Task Match_DoesNotDeductUntilMove()
    {
        await using var fx = await MatchFixture.CreateAsync(new DateTimeOffset(2026, 5, 31, 2, 5, 0, TimeSpan.Zero));
        await fx.Match.StartMatchAsync("wx-m1");
        var aux = BattlefieldStateHelper.LoadAux(await fx.Db.Players.FirstAsync(x => x.WxId == "wx-m1"));
        Assert.Equal(0, aux.WeeklyEntriesUsed);
    }

    [Fact]
    public void Schedule_MoveWindow_Countdown()
    {
        var cfg = new Content.Models.BattlefieldScheduleConfig();
        var tz = BattlefieldSchedule.ResolveTimeZone(cfg);
        var start = new DateTime(2026, 5, 31, 10, 15, 0);
        var slot = BattlefieldSchedule.BuildSlot(start, cfg, tz);
        var early = slot.MovePhaseUtc.AddSeconds(-30);
        Assert.False(BattlefieldSchedule.CanMoveBeforeStart(early, slot));
        Assert.True(BattlefieldSchedule.SecondsUntilMoveWindow(early, slot) > 0);
    }

    private sealed class CombatFixture : IAsyncDisposable
    {
        public XiuxianDbContext Db { get; }
        public BattlefieldCombatService Combat { get; }
        public BattlefieldCombatStateStore CombatStore { get; }
        public GameConfigStore Config { get; }
        public BattlefieldPhase17Tests.FixedClock Clock { get; }
        private readonly ServiceProvider _sp;
        private readonly SqliteConnection _conn;

        private CombatFixture(SqliteConnection conn, ServiceProvider sp)
        {
            _conn = conn;
            _sp = sp;
            Db = sp.GetRequiredService<XiuxianDbContext>();
            Combat = sp.GetRequiredService<BattlefieldCombatService>();
            CombatStore = sp.GetRequiredService<BattlefieldCombatStateStore>();
            Config = sp.GetRequiredService<GameConfigStore>();
            Clock = (BattlefieldPhase17Tests.FixedClock)sp.GetRequiredService<IBattlefieldClock>();
        }

        public static async Task<CombatFixture> CreateAsync()
        {
            var conn = new SqliteConnection("Data Source=:memory:");
            await conn.OpenAsync();
            var db = new XiuxianDbContext(new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(conn).Options);
            await db.Database.EnsureCreatedAsync();
            var config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
            await config.LoadAsync();
            var clock = new BattlefieldPhase17Tests.FixedClock(DateTimeOffset.UtcNow);
            var services = new ServiceCollection();
            services.AddSingleton(clock);
            services.AddSingleton<IBattlefieldClock>(clock);
            services.AddSingleton(new BattlefieldMatchStateStore());
            services.AddSingleton(new BattlefieldCombatStateStore());
            services.AddSingleton<IBattlefieldCombatRandom, SystemBattlefieldCombatRandom>();
            services.AddSingleton(config);
            services.AddSingleton(db);
            services.AddLogging();
            services.AddSingleton<Abstractions.Players.IPlayerActivityService, FakePlayerActivityService>();
            services.AddSingleton<Abstractions.WeChat.IWeChatSender, FakeWeChatSender>();
            services.AddScoped<BattlefieldCombatReportSender>();
            services.AddScoped<BattlefieldCombatService>();
            var sp = services.BuildServiceProvider();
            return new CombatFixture(conn, sp);
        }

        public BattlefieldCombatInstance CreateCombat(string wxA, string wxB, int meritA = 0) =>
            BattlefieldCombatFixtureHelper.CreateCombat(Db, CombatStore, Clock, wxA, wxB, meritA: meritA);

        public void AdvanceMove(BattlefieldCombatInstance c, string wx, bool pendingInvincible = false)
        {
            var p = c.Participants.First(x => x.WxId == wx);
            p.Phase = BattlefieldParticipantPhase.Alive;
            p.EnteredBattleAt = Clock.UtcNow;
            p.PendingReviveInvincibility = pendingInvincible;
            p.MoveEndsAt = null;
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await _conn.DisposeAsync();
            _sp.Dispose();
        }
    }

    private sealed class FakeRealtimeCombat : Abstractions.Combat.IRealtimeCombatService
    {
        public Task<bool> IsInCombatAsync(string wxId, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<bool> IsInRunRingTaofaAsync(string wxId, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<string?> GetDungeonCombatStatusAsync(string wxId, CancellationToken cancellationToken = default) => Task.FromResult<string?>(null);
        public Task<Abstractions.Combat.RealtimeBattleResult?> ConsumeBattleResultAsync(string wxId, CancellationToken cancellationToken = default) => Task.FromResult<Abstractions.Combat.RealtimeBattleResult?>(null);
        public Task<(bool Handled, string? Reply)> TryHandleCombatInputAsync(string wxId, string inputText, CancellationToken cancellationToken = default) => Task.FromResult((false, (string?)null));
        public Task<(bool Ok, string Reply)> StartDungeonFightAsync(string a, long b, int c, CancellationToken ct = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> StartHardDungeonFightAsync(string a, int b, int c, CancellationToken ct = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> StartExpeditionFightAsync(string a, string b, int c, CancellationToken ct = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> StartExpeditionDungeonFightAsync(string a, int b, long c, bool d, CancellationToken ct = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> StartBossFightAsync(string wxId, CancellationToken ct = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> StartRunRingTaofaAsync(string wxId, CancellationToken ct = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> StartArenaFightAsync(string a, string b, CancellationToken ct = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> StartRaidFightAsync(string a, long b, CancellationToken ct = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> StartXianNuDuelAsync(string a, long b, long c, CancellationToken ct = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> StartLundaoFightAsync(string a, string b, long c, CancellationToken ct = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> StartWildernessPkFightAsync(string a, long b, CancellationToken ct = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> StartDuelFightAsync(string a, string b, CancellationToken ct = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> ForfeitAsync(string wxId, CancellationToken ct = default) => Task.FromResult((false, ""));
    }

    private sealed class MatchFixture : IAsyncDisposable
    {
        public XiuxianDbContext Db { get; }
        public BattlefieldMatchService Match { get; }
        private readonly ServiceProvider _sp;
        private readonly SqliteConnection _conn;

        private MatchFixture(SqliteConnection conn, ServiceProvider sp)
        {
            _conn = conn;
            _sp = sp;
            Db = sp.GetRequiredService<XiuxianDbContext>();
            Match = sp.GetRequiredService<BattlefieldMatchService>();
        }

        public static async Task<MatchFixture> CreateAsync(DateTimeOffset utcNow)
        {
            var conn = new SqliteConnection("Data Source=:memory:");
            await conn.OpenAsync();
            var db = new XiuxianDbContext(new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(conn).Options);
            await db.Database.EnsureCreatedAsync();
            db.Players.Add(new PlayerEntity
            {
                WxId = "wx-m1",
                NickName = "t",
                Level = 150,
                PotConstitution = 2000,
                PotStrength = 2000,
                PotEndurance = 2000,
                PotAgility = 2000,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });
            await db.SaveChangesAsync();
            var config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
            await config.LoadAsync();
            var clock = new BattlefieldPhase17Tests.FixedClock(utcNow);
            var services = new ServiceCollection();
            services.AddSingleton(clock);
            services.AddSingleton<IBattlefieldClock>(clock);
            services.AddSingleton(new BattlefieldMatchStateStore());
            services.AddSingleton(new BattlefieldCombatStateStore());
            services.AddSingleton<IBattlefieldCombatRandom, SystemBattlefieldCombatRandom>();
            services.AddSingleton(config);
            services.AddSingleton(db);
            services.AddSingleton<Abstractions.Combat.IRealtimeCombatService, FakeRealtimeCombat>();
            services.AddScoped<BattlefieldAiPlayerFactory>();
            services.AddScoped<BattlefieldMatchService>();
            var sp = services.BuildServiceProvider();
            return new MatchFixture(conn, sp);
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await _conn.DisposeAsync();
            _sp.Dispose();
        }
    }
}

internal static class BattlefieldCombatFixtureHelper
{
    public static BattlefieldCombatInstance CreateCombat(
        XiuxianDbContext db,
        BattlefieldCombatStateStore store,
        BattlefieldPhase17Tests.FixedClock clock,
        string wxA,
        string wxB,
        int meritA = 0)
    {
        foreach (var wx in new[] { wxA, wxB })
        {
            if (db.Players.Any(p => p.WxId == wx)) continue;
            db.Players.Add(new PlayerEntity
            {
                WxId = wx,
                Level = 150,
                BattlefieldRankId = 5,
                BattlefieldMerit = meritA,
                SeasonBattlefieldMerit = meritA,
                PotConstitution = 2000,
                PotStrength = 2000,
                PotEndurance = 2000,
                PotAgility = 2000,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            });
        }
        db.SaveChanges();
        var now = clock.UtcNow;
        var combat = new BattlefieldCombatInstance
        {
            CombatId = "t",
            SlotKey = "s",
            StartUtc = now,
            EndUtc = now.AddMinutes(8),
            Participants =
            [
                NewPart("A", 1, wxA),
                NewPart("B", 1, wxB)
            ]
        };
        store.SaveCombat(combat);
        return combat;
    }

    private static BattlefieldCombatParticipant NewPart(string side, int slot, string wx) => new()
    {
        Key = $"{side}-{slot}",
        Side = side,
        Slot = slot,
        WxId = wx,
        MaxHp = 10_000_000,
        Hp = 10_000_000,
        Attack = 100,
        CombatPower = 10_000,
        Phase = BattlefieldParticipantPhase.Prepare
    };
}
