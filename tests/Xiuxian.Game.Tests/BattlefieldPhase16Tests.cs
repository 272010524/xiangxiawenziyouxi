using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Abstractions.Battlefield;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Battlefield;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Dungeons;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class BattlefieldPhase16Tests
{
    private sealed class FixedClock(DateTimeOffset utcNow) : IBattlefieldClock
    {
        public DateTimeOffset UtcNow { get; set; } = utcNow;
    }

    [Fact]
    public void Schedule_1000_to_1013_Registers_1015_Slot()
    {
        var cfg = new BattlefieldScheduleConfig();
        var tz = BattlefieldSchedule.ResolveTimeZone(cfg);
        var local = new DateTime(2026, 5, 31, 10, 5, 0);
        var utc = BattlefieldSchedule.ToUtc(local, tz);
        var slot = BattlefieldSchedule.ResolveRegistrationSlot(utc, cfg, tz);
        Assert.NotNull(slot);
        Assert.Contains("10:15", slot!.SlotKey);
    }

    [Fact]
    public void Schedule_1014_Registers_Next_1030_Slot()
    {
        var cfg = new BattlefieldScheduleConfig();
        var tz = BattlefieldSchedule.ResolveTimeZone(cfg);
        var local = new DateTime(2026, 5, 31, 10, 14, 0);
        var utc = BattlefieldSchedule.ToUtc(local, tz);
        var slot = BattlefieldSchedule.ResolveRegistrationSlot(utc, cfg, tz);
        Assert.NotNull(slot);
        Assert.Contains("10:30", slot!.SlotKey);
    }

    [Fact]
    public void Schedule_LockBlocksCancel_At_1012_For_1015()
    {
        var cfg = new BattlefieldScheduleConfig();
        var tz = BattlefieldSchedule.ResolveTimeZone(cfg);
        var start = new DateTime(2026, 5, 31, 10, 15, 0);
        var slot = BattlefieldSchedule.BuildSlot(start, cfg, tz);
        var atLock = slot.LockUtc.AddMinutes(1);
        Assert.False(BattlefieldSchedule.CanCancelMatch(atLock, slot));
    }

    [Fact]
    public void WeeklyReset_Monday_ClearsUsed()
    {
        var aux = new BattlefieldAuxState { WeeklyEntriesUsed = 50, WeeklyEntriesResetKey = "2026-05-19" };
        var monday = new DateTimeOffset(2026, 5, 25, 1, 0, 0, TimeSpan.Zero);
        BattlefieldStateHelper.EnsureWeeklyEntries(aux, monday, 70);
        Assert.Equal(0, aux.WeeklyEntriesUsed);
        Assert.Equal("2026-05-25", aux.WeeklyEntriesResetKey);
    }

    [Fact]
    public async Task Match_Succeeds_DoesNotDeductWeekly()
    {
        await using var fx = await BattlefieldTestFixture.CreateAsync(new DateTimeOffset(2026, 5, 31, 2, 5, 0, TimeSpan.Zero));
        var (ok, reply) = await fx.Match.StartMatchAsync("wx-m1");
        Assert.True(ok, reply);
        var p = await fx.Db.Players.FirstAsync(x => x.WxId == "wx-m1");
        var aux = BattlefieldStateHelper.LoadAux(p);
        Assert.Equal(0, aux.WeeklyEntriesUsed);
        Assert.NotNull(aux.QueuedSlotKey);
    }

    [Fact]
    public async Task Match_Banned_Fails()
    {
        await using var fx = await BattlefieldTestFixture.CreateAsync(new DateTimeOffset(2026, 5, 31, 2, 5, 0, TimeSpan.Zero));
        var p = await fx.Db.Players.FirstAsync(x => x.WxId == "wx-m1");
        var aux = BattlefieldStateHelper.LoadAux(p);
        aux.BannedUntil = DateTimeOffset.UtcNow.AddDays(1);
        BattlefieldStateHelper.SaveAux(p, aux);
        await fx.Db.SaveChangesAsync();
        var (ok, reply) = await fx.Match.StartMatchAsync("wx-m1");
        Assert.False(ok);
        Assert.Contains("禁赛", reply);
    }

    [Fact]
    public async Task CreateTeam_RequiresMatch()
    {
        await using var fx = await BattlefieldTestFixture.CreateAsync(new DateTimeOffset(2026, 5, 31, 2, 5, 0, TimeSpan.Zero));
        var (ok, reply) = await fx.Match.CreateTeamAsync("wx-m1");
        Assert.False(ok);
        Assert.Contains("请先匹配", reply);
    }

    [Fact]
    public async Task Lock_Fills_Ai_For_Solo()
    {
        await using var fx = await BattlefieldTestFixture.CreateAsync(new DateTimeOffset(2026, 5, 31, 2, 12, 0, TimeSpan.Zero));
        await fx.Match.StartMatchAsync("wx-m1");
        fx.Match.ProcessSlotLock("2026-05-31T10:15");
        var aux = BattlefieldStateHelper.LoadAux(await fx.Db.Players.FirstAsync(x => x.WxId == "wx-m1"));
        var match = fx.Store.GetMatch(aux.QueuedSlotKey!);
        Assert.NotNull(match);
        Assert.Equal(3, match!.TeamA.Members.Count);
        Assert.True(match.TeamA.Members.Count(m => m.IsAi) >= 2);
        Assert.Equal(3, match.TeamB.Members.Count);
    }

    [Fact]
    public async Task ActivityGuard_Blocks_Dungeon()
    {
        await using var fx = await BattlefieldTestFixture.CreateAsync(new DateTimeOffset(2026, 5, 31, 2, 5, 0, TimeSpan.Zero));
        await fx.Match.StartMatchAsync("wx-m1");
        var (blocked, msg) = fx.Guard.TryBlockCombatActivity("wx-m1");
        Assert.True(blocked);
        Assert.Contains("已匹配战场", msg);
    }

    private sealed class BattlefieldTestFixture : IAsyncDisposable
    {
        public XiuxianDbContext Db { get; }
        public BattlefieldMatchService Match { get; }
        public IBattlefieldActivityGuard Guard { get; }
        public BattlefieldMatchStateStore Store { get; }
        private readonly SqliteConnection _connection;
        private readonly ServiceProvider _sp;

        private BattlefieldTestFixture(SqliteConnection connection, ServiceProvider sp)
        {
            _connection = connection;
            _sp = sp;
            Db = sp.GetRequiredService<XiuxianDbContext>();
            Match = sp.GetRequiredService<BattlefieldMatchService>();
            Guard = sp.GetRequiredService<IBattlefieldActivityGuard>();
            Store = sp.GetRequiredService<BattlefieldMatchStateStore>();
        }

        public static async Task<BattlefieldTestFixture> CreateAsync(DateTimeOffset utcNow)
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(connection).Options;
            var db = new XiuxianDbContext(options);
            await db.Database.EnsureCreatedAsync();
            db.Players.Add(new PlayerEntity
            {
                WxId = "wx-m1",
                NickName = "测试",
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
            var clock = new FixedClock(utcNow);
            var store = new BattlefieldMatchStateStore();
            var services = new ServiceCollection();
            services.AddSingleton(clock);
            services.AddSingleton<IBattlefieldClock>(clock);
            services.AddSingleton(store);
            services.AddSingleton(config);
            services.AddSingleton(db);
            services.AddSingleton<Abstractions.Combat.IRealtimeCombatService, FakeCombat>();
            services.AddLogging();
            services.AddSingleton<Abstractions.Players.IPlayerActivityService, FakePlayerActivityService>();
            services.AddSingleton<Abstractions.WeChat.IWeChatSender, FakeWeChatSender>();
            services.AddScoped<BattlefieldAiPlayerFactory>();
            services.AddSingleton<BattlefieldCombatStateStore>();
            services.AddSingleton<IBattlefieldCombatRandom, SystemBattlefieldCombatRandom>();
            services.AddScoped<BattlefieldCombatReportSender>();
            services.AddScoped<BattlefieldMatchService>();
            services.AddScoped<BattlefieldCombatService>();
            services.AddScoped<IBattlefieldMatchService>(sp => sp.GetRequiredService<BattlefieldMatchService>());
            services.AddScoped<IBattlefieldCombatService>(sp => sp.GetRequiredService<BattlefieldCombatService>());
            services.AddScoped<IBattlefieldActivityGuard, BattlefieldActivityGuardFacade>();
            var sp = services.BuildServiceProvider();
            return new BattlefieldTestFixture(connection, sp);
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await _connection.DisposeAsync();
            _sp.Dispose();
        }

        private sealed class FakeCombat : Abstractions.Combat.IRealtimeCombatService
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
    }
}
