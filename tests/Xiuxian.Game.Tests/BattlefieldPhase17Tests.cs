using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Abstractions.Battlefield;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Battlefield;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class BattlefieldPhase17Tests
{
    internal sealed class FixedClock(DateTimeOffset utcNow) : IBattlefieldClock
    {
        public DateTimeOffset UtcNow { get; set; } = utcNow;
    }

    private sealed class SeqRandom : IBattlefieldCombatRandom
    {
        private readonly Queue<int> _ints = new();
        public void Enqueue(int v) => _ints.Enqueue(v);
        public int Next(int minInclusive, int maxExclusive) =>
            _ints.Count > 0 ? _ints.Dequeue() : minInclusive;
        public double NextDouble() => 0.5;
    }

    [Fact]
    public void Parser_攻击A_IsRejected()
    {
        Assert.False(BattlefieldCombatActionParser.TryParse("攻击A", out _));
    }

    [Fact]
    public void Parser_And_LegacyFormats_Accepted()
    {
        Assert.True(BattlefieldCombatActionParser.TryParse("A", out var a) && a.IsBasicAttack);
        Assert.True(BattlefieldCombatActionParser.TryParse("BOSS#A", out var b) && b.IsBasicAttack);
        Assert.True(BattlefieldCombatActionParser.TryParse("@机器人A", out var c) && c.IsBasicAttack && c.TargetSlot is null);
        Assert.True(BattlefieldCombatActionParser.TryParse("A#2", out var d) && d.TargetSlot == 2);
        Assert.True(BattlefieldCombatActionParser.TryParse("烈火术#2", out var e) && e.SkillCommand == "烈火术");
    }

    [Fact]
    public async Task Move_DeductsWeekly_OnFirstMove()
    {
        await using var fx = await Fixture.CreateAsync();
        var combat = fx.CreateCombat("wx-a", "wx-b");
        var (ok, reply) = await fx.Combat.MoveBattlefieldAsync("wx-a");
        Assert.True(ok);
        Assert.Contains("开始往战场移动", reply);
        var p = await fx.Db.Players.FirstAsync(x => x.WxId == "wx-a");
        var aux = BattlefieldStateHelper.LoadAux(p);
        Assert.Equal(1, aux.WeeklyEntriesUsed);
        Assert.True(aux.CombatLocked);
    }

    [Fact]
    public async Task Attack_CdSilent_NoReply()
    {
        await using var fx = await Fixture.CreateAsync();
        var combat = fx.CreateCombat("wx-a", "wx-b");
        await fx.Combat.MoveBattlefieldAsync("wx-a");
        fx.AdvanceMove(combat, "wx-a");
        var (h1, r1) = await fx.Combat.TryHandleCombatInputAsync("wx-a", "A");
        Assert.True(h1);
        var (h2, r2) = await fx.Combat.TryHandleCombatInputAsync("wx-a", "A");
        Assert.True(h2);
        Assert.Null(r2);
    }

    [Fact]
    public async Task Lose_DoesNotDeduct_BaseMerit()
    {
        await using var fx = await Fixture.CreateAsync();
        var combat = fx.CreateCombat("wx-a", "wx-b", rankA: 12, meritA: 1000, meritB: 1000);
        fx.ForceOutcome(combat, BattlefieldCombatOutcome.TeamBWins);
        await fx.Combat.SettleCombatForTestsAsync(combat);
        var loser = await fx.Db.Players.FirstAsync(x => x.WxId == "wx-a");
        Assert.Equal(1000, loser.BattlefieldMerit);
    }

    [Fact]
    public async Task Win_Grants_200_For_Rank12()
    {
        await using var fx = await Fixture.CreateAsync();
        var combat = fx.CreateCombat("wx-a", "wx-b", rankA: 12, meritA: 0);
        fx.ForceOutcome(combat, BattlefieldCombatOutcome.TeamAWins);
        await fx.Combat.SettleCombatForTestsAsync(combat);
        var w = await fx.Db.Players.FirstAsync(x => x.WxId == "wx-a");
        Assert.Equal(200, w.BattlefieldMerit);
    }

    [Fact]
    public async Task KillLimit_Ends_At_30()
    {
        await using var fx = await Fixture.CreateAsync();
        var combat = fx.CreateCombat("wx-a", "wx-b");
        combat.TeamAKills = 30;
        fx.Combat.Tick(fx.Clock.UtcNow);
        Assert.True(combat.Settled);
        Assert.Equal(BattlefieldCombatOutcome.TeamAWins, combat.Outcome);
    }

    [Fact]
    public async Task Afk_NoEnter_After_60s()
    {
        await using var fx = await Fixture.CreateAsync();
        var combat = fx.CreateCombat("wx-a", "wx-b");
        fx.Clock.UtcNow = combat.StartUtc.AddSeconds(61);
        fx.Combat.Tick(fx.Clock.UtcNow);
        var p = combat.Participants.First(x => x.WxId == "wx-a");
        Assert.Equal(BattlefieldParticipantPhase.AfkControlled, p.Phase);
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public XiuxianDbContext Db { get; }
        public BattlefieldCombatService Combat { get; }
        public BattlefieldCombatStateStore Store { get; }
        public FixedClock Clock { get; }
        private readonly ServiceProvider _sp;
        private readonly SqliteConnection _conn;

        private Fixture(SqliteConnection conn, ServiceProvider sp)
        {
            _conn = conn;
            _sp = sp;
            Db = sp.GetRequiredService<XiuxianDbContext>();
            Combat = sp.GetRequiredService<BattlefieldCombatService>();
            Store = sp.GetRequiredService<BattlefieldCombatStateStore>();
            Clock = (FixedClock)sp.GetRequiredService<IBattlefieldClock>();
        }

        public static async Task<Fixture> CreateAsync()
        {
            var conn = new SqliteConnection("Data Source=:memory:");
            await conn.OpenAsync();
            var db = new XiuxianDbContext(new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(conn).Options);
            await db.Database.EnsureCreatedAsync();
            var config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
            await config.LoadAsync();
            var clock = new FixedClock(DateTimeOffset.UtcNow);
            var services = new ServiceCollection();
            services.AddSingleton(clock);
            services.AddSingleton<IBattlefieldClock>(clock);
            services.AddSingleton(new BattlefieldMatchStateStore());
            services.AddSingleton(new BattlefieldCombatStateStore());
            services.AddSingleton<IBattlefieldCombatRandom>(new SeqRandom());
            services.AddSingleton(config);
            services.AddSingleton(db);
            services.AddLogging();
            services.AddSingleton<Abstractions.Players.IPlayerActivityService, FakePlayerActivityService>();
            services.AddSingleton<Abstractions.WeChat.IWeChatSender, FakeWeChatSender>();
            services.AddScoped<BattlefieldCombatReportSender>();
            services.AddScoped<BattlefieldCombatService>();
            var sp = services.BuildServiceProvider();
            return new Fixture(conn, sp);
        }

        public BattlefieldCombatInstance CreateCombat(
            string wxA, string wxB, int rankA = 5, long meritA = 0, long meritB = 0)
        {
            foreach (var (wx, rank, merit) in new[] { (wxA, rankA, meritA), (wxB, 4, meritB) })
            {
                Db.Players.Add(new PlayerEntity
                {
                    WxId = wx,
                    NickName = wx,
                    Level = 150,
                    BattlefieldRankId = rank,
                    BattlefieldStage = 1,
                    BattlefieldStars = 3,
                    BattlefieldMerit = (int)merit,
                    SeasonBattlefieldMerit = (int)merit,
                    PotConstitution = 2000,
                    PotStrength = 2000,
                    PotEndurance = 2000,
                    PotAgility = 2000,
                    CreatedAt = DateTimeOffset.UtcNow,
                    UpdatedAt = DateTimeOffset.UtcNow
                });
            }
            Db.SaveChanges();
            var now = Clock.UtcNow;
            var combat = new BattlefieldCombatInstance
            {
                CombatId = "test",
                SlotKey = "slot",
                StartUtc = now,
                EndUtc = now.AddMinutes(8),
                Participants =
                [
                    NewPart("A", 1, wxA, rankA, 10_000),
                    NewPart("B", 1, wxB, 4, 10_000)
                ]
            };
            Store.SaveCombat(combat);
            return combat;
        }

        public void AdvanceMove(BattlefieldCombatInstance combat, string wxId)
        {
            var p = combat.Participants.First(x => x.WxId == wxId);
            p.Phase = BattlefieldParticipantPhase.Alive;
            p.EnteredBattleAt = Clock.UtcNow;
            p.MoveEndsAt = null;
        }

        public void ForceOutcome(BattlefieldCombatInstance combat, BattlefieldCombatOutcome outcome)
        {
            combat.Outcome = outcome;
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await _conn.DisposeAsync();
            _sp.Dispose();
        }

        private static BattlefieldCombatParticipant NewPart(string side, int slot, string wx, int rank, long power) => new()
        {
            Key = $"{side}-{slot}",
            Side = side,
            Slot = slot,
            WxId = wx,
            DisplayName = wx,
            MaxHp = 10_000_000,
            Hp = 10_000_000,
            Attack = 100,
            CombatPower = power,
            BattlefieldRankId = rank,
            Phase = BattlefieldParticipantPhase.Prepare
        };
    }
}
