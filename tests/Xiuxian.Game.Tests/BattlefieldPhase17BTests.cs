using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Abstractions.Battlefield;
using Xiuxian.Game.Abstractions.Messages;
using Xiuxian.Game.Abstractions.Combat;
using Xiuxian.Game.Abstractions.Players;
using Xiuxian.Game.Abstractions.WeChat;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Battlefield;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class BattlefieldPhase17BTests
{
    private const string MatchGroup = "match-group@chatroom";
    private const string OtherGroup = "other-group@chatroom";

    [Fact]
    public async Task Report_UsesMatchChatId_NotLastChatId()
    {
        await using var fx = await BfFixture.CreateAsync();
        var activity = (FakePlayerActivityService)fx.Sp.GetRequiredService<IPlayerActivityService>();
        var sender = (FakeWeChatSender)fx.Sp.GetRequiredService<IWeChatSender>();
        activity.SetChatId("wx-a", OtherGroup);
        var combat = fx.CreateCombat("wx-a", "wx-b");
        combat.Participants.First(x => x.WxId == "wx-a").ChatId = MatchGroup;
        combat.Outcome = BattlefieldCombatOutcome.TeamAWins;
        await fx.Combat.SettleCombatForTestsAsync(combat);
        Assert.Single(sender.Sent);
        Assert.Equal(MatchGroup, sender.Sent[0].Message.ChatId);
    }

    [Fact]
    public async Task Report_MissingChatId_DoesNotThrow_SettlementOk()
    {
        await using var fx = await BfFixture.CreateAsync();
        var combat = fx.CreateCombat("wx-a", "wx-b");
        combat.Outcome = BattlefieldCombatOutcome.TeamAWins;
        await fx.Combat.SettleCombatForTestsAsync(combat);
        var p = await fx.Db.Players.FirstAsync(x => x.WxId == "wx-a");
        Assert.True(p.BattlefieldMerit >= 0);
    }

    [Fact]
    public async Task Report_SenderFailure_StillSettles()
    {
        await using var fx = await BfFixture.CreateAsync(useFailingSender: true);
        var sender = fx.Sp.GetRequiredService<IWeChatSender>();
        Assert.IsType<FailingWeChatSender>(sender);
        var combat = fx.CreateCombat("wx-a", "wx-b");
        combat.Participants.First(x => x.WxId == "wx-a").ChatId = MatchGroup;
        combat.Outcome = BattlefieldCombatOutcome.TeamAWins;
        await fx.Combat.SettleCombatForTestsAsync(combat);
        var store = fx.Sp.GetRequiredService<BattlefieldPendingReportStore>();
        var pending = store.Load().Reports.Any(r => r.WxId == "wx-a" && r.Status != BattlefieldPendingReportStatus.Sent);
        Assert.True(pending);
        var p = await fx.Db.Players.FirstAsync(x => x.WxId == "wx-a");
        Assert.NotEqual(0, BattlefieldStateHelper.LoadAux(p).Records.Count);
    }

    [Fact]
    public async Task Match_InOtherGroup_StillBindsMatchChat()
    {
        await using var fx = await BfFixture.CreateMatchAsync();
        await fx.Match.StartMatchAsync("wx-m1", MatchGroup);
        var activity = (FakePlayerActivityService)fx.Sp.GetRequiredService<IPlayerActivityService>();
        await activity.NoteActivityAsync("wx-m1", OtherGroup);
        var aux = BattlefieldStateHelper.LoadAux(await fx.Db.Players.FirstAsync(x => x.WxId == "wx-m1"));
        Assert.Equal(MatchGroup, aux.BattlefieldChatId);
    }

    [Fact]
    public async Task PreparePhase_A_DoesNotDamage()
    {
        await using var fx = await BfFixture.CreateAsync();
        var combat = fx.CreateCombat("wx-a", "wx-b");
        var b = combat.Participants.First(x => x.WxId == "wx-b");
        var hp = b.Hp;
        var (h, _) = await fx.Combat.TryHandleCombatInputAsync("wx-a", "A");
        Assert.False(h);
        Assert.Equal(hp, b.Hp);
    }

    [Fact]
    public async Task NonBattlefield_A_NotHandled()
    {
        await using var fx = await BfFixture.CreateAsync();
        var (h, r) = await fx.Combat.TryHandleCombatInputAsync("wx-nobody", "A");
        Assert.False(h);
        Assert.Null(r);
        var (h2, _) = await fx.Combat.TryHandleCombatInputAsync("wx-nobody", "A#1");
        Assert.False(h2);
    }

    [Fact]
    public void SkillMultiplier_MappedKey_InConfig()
    {
        var config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        config.LoadAsync().GetAwaiter().GetResult();
        var rules = config.BattlefieldRules.Combat;
        Assert.True(rules.SkillMultiplierTypes.TryGetValue("lieyan", out var t));
        Assert.Equal("elementalRootSkill1", t);
        Assert.Equal(1.10, rules.ElementalRootSkill1Multiplier, 2);
    }

    [Fact]
    public async Task Combat_EndsAt30Kills_WithoutWaiting8Min()
    {
        await using var fx = await BfFixture.CreateAsync();
        var combat = fx.CreateCombat("wx-a", "wx-b");
        combat.TeamAKills = rulesWinLimit(fx);
        fx.Combat.Tick(fx.Clock.UtcNow);
        Assert.True(combat.Settled);
    }

    [Fact]
    public async Task Combat_Timeout_EndsByClock()
    {
        await using var fx = await BfFixture.CreateAsync();
        var combat = fx.CreateCombat("wx-a", "wx-b");
        fx.AdvanceMove(combat, "wx-a");
        fx.AdvanceMove(combat, "wx-b");
        fx.Combat.Tick(combat.EndUtc.AddSeconds(1));
        Assert.True(combat.Settled);
    }

    [Fact]
    public async Task PendingReport_RetriesAfterRestart()
    {
        await using var fx = await BfFixture.CreateAsync();
        var store = fx.Sp.GetRequiredService<BattlefieldPendingReportStore>();
        store.Save(new BattlefieldPendingReportFile
        {
            Reports =
            [
                new BattlefieldPendingReport
                {
                    Id = "r1",
                    WxId = "wx-a",
                    ChatId = MatchGroup,
                    Text = "test",
                    Status = BattlefieldPendingReportStatus.Pending,
                    CreatedAt = DateTimeOffset.UtcNow,
                    NextRetryAt = DateTimeOffset.UtcNow
                }
            ]
        });
        var dispatch = fx.Sp.GetRequiredService<BattlefieldReportDispatchService>();
        await dispatch.ProcessPendingAsync();
        var sender = (FakeWeChatSender)fx.Sp.GetRequiredService<IWeChatSender>();
        Assert.Single(sender.Sent);
        Assert.Empty(store.Load().Reports);
    }

    [Fact]
    public async Task Recovery_ClearsBattlefieldChatId()
    {
        await using var fx = await BfFixture.CreateAsync();
        var weekKey = BattlefieldStateHelper.MondayWeekKey(DateTimeOffset.UtcNow);
        fx.Db.Players.Add(new PlayerEntity
        {
            WxId = "wx-rc",
            Level = 100,
            BattlefieldJson = $$"""{"battlefieldChatId":"g@chatroom","combatLocked":true,"activeCombatId":"gone","weeklyEntriesResetKey":"{{weekKey}}"}""",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await fx.Db.SaveChangesAsync();
        await BattlefieldRuntimeRecovery.RecoverPlayersAsync(fx.Db, fx.CombatStore, fx.Config, CancellationToken.None);
        var aux = BattlefieldStateHelper.LoadAux(await fx.Db.Players.FirstAsync(x => x.WxId == "wx-rc"));
        Assert.Null(aux.BattlefieldChatId);
    }

    private static int rulesWinLimit(BfFixture fx) => fx.Config.BattlefieldRules.Combat.WinKillLimit;

    private sealed class FailingWeChatSender : IWeChatSender
    {
        public Task SendAsync(OutboundMessage message, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("send failed");
    }

    private sealed class BfFixture : IAsyncDisposable
    {
        public XiuxianDbContext Db { get; }
        public BattlefieldCombatService Combat { get; }
        public BattlefieldMatchService? Match { get; }
        public BattlefieldCombatStateStore CombatStore { get; }
        public GameConfigStore Config { get; }
        public BattlefieldPhase17Tests.FixedClock Clock { get; }
        public ServiceProvider Sp { get; }
        private readonly SqliteConnection _conn;

        private BfFixture(SqliteConnection conn, ServiceProvider sp, bool withMatch)
        {
            _conn = conn;
            Sp = sp;
            Db = sp.GetRequiredService<XiuxianDbContext>();
            Combat = sp.GetRequiredService<BattlefieldCombatService>();
            CombatStore = sp.GetRequiredService<BattlefieldCombatStateStore>();
            Config = sp.GetRequiredService<GameConfigStore>();
            Clock = (BattlefieldPhase17Tests.FixedClock)sp.GetRequiredService<IBattlefieldClock>();
            if (withMatch) Match = sp.GetRequiredService<BattlefieldMatchService>();
        }

        public static Task<BfFixture> CreateAsync(bool useFailingSender = false) =>
            CreateCoreAsync(withMatch: false, useFailingSender);

        public static Task<BfFixture> CreateMatchAsync() => CreateCoreAsync(withMatch: true, false);

        private static async Task<BfFixture> CreateCoreAsync(bool withMatch, bool useFailingSender)
        {
            var conn = new SqliteConnection("Data Source=:memory:");
            await conn.OpenAsync();
            var db = new XiuxianDbContext(new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(conn).Options);
            await db.Database.EnsureCreatedAsync();
            db.Players.Add(new PlayerEntity
            {
                WxId = "wx-m1",
                NickName = "m1",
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
            var clock = new BattlefieldPhase17Tests.FixedClock(new DateTimeOffset(2026, 5, 31, 2, 5, 0, TimeSpan.Zero));
            var services = new ServiceCollection();
            services.AddSingleton(clock);
            services.AddSingleton<IBattlefieldClock>(clock);
            services.AddSingleton(new BattlefieldMatchStateStore());
            services.AddSingleton(new BattlefieldCombatStateStore());
            services.AddSingleton<IBattlefieldCombatRandom, SystemBattlefieldCombatRandom>();
            services.AddSingleton(config);
            services.AddSingleton(db);
            services.AddLogging();
            BattlefieldCombatTestServices.AddCombatStack(services);
            if (useFailingSender)
                services.AddSingleton<IWeChatSender, FailingWeChatSender>();
            else
                services.AddSingleton<IWeChatSender, FakeWeChatSender>();
            if (withMatch)
            {
                services.AddSingleton<IRealtimeCombatService, FakeRealtimeCombat>();
                services.AddScoped<BattlefieldAiPlayerFactory>();
                services.AddScoped<BattlefieldMatchService>();
            }
            var sp = services.BuildServiceProvider();
            return new BfFixture(conn, sp, withMatch);
        }

        public BattlefieldCombatInstance CreateCombat(string wxA, string wxB) =>
            BattlefieldCombatFixtureHelper.CreateCombat(Db, CombatStore, Clock, wxA, wxB);

        public void AdvanceMove(BattlefieldCombatInstance c, string wx)
        {
            var p = c.Participants.First(x => x.WxId == wx);
            p.Phase = BattlefieldParticipantPhase.Alive;
            p.EnteredBattleAt = Clock.UtcNow;
            p.MoveEndsAt = null;
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await _conn.DisposeAsync();
            Sp.Dispose();
        }
    }

    private sealed class FakeRealtimeCombat : IRealtimeCombatService
    {
        public Task<bool> IsInCombatAsync(string wxId, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<bool> IsInRunRingTaofaAsync(string wxId, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<string?> GetDungeonCombatStatusAsync(string wxId, CancellationToken cancellationToken = default) => Task.FromResult<string?>(null);
        public Task<RealtimeBattleResult?> ConsumeBattleResultAsync(string wxId, CancellationToken cancellationToken = default) => Task.FromResult<RealtimeBattleResult?>(null);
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
}
