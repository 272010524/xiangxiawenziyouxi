using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Abstractions.Battlefield;
using Xiuxian.Game.Abstractions.Combat;
using Xiuxian.Game.Abstractions.Players;
using Xiuxian.Game.Abstractions.WeChat;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Battlefield;
using Xiuxian.Game.Core.Gm;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class BattlefieldGmBypassTests
{
  private static readonly DateTimeOffset ClosedUtc = new(2026, 6, 1, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task NormalPlayer_OutsideSchedule_MatchFails()
    {
        await using var fx = await Fixture.CreateAsync(ClosedUtc, isGm: false, unlimitedBattlefield: false);
        var (ok, reply) = await fx.Match.StartMatchAsync("p1");
        Assert.False(ok);
        Assert.Contains("开放时间", reply);
    }

    [Fact]
    public async Task GmPlayer_OutsideSchedule_MatchSucceeds()
    {
        await using var fx = await Fixture.CreateAsync(ClosedUtc, isGm: true, unlimitedBattlefield: false);
        var (ok, _) = await fx.Match.StartMatchAsync("p1");
        Assert.True(ok);
    }

    [Fact]
    public async Task UnlimitedBattlefieldFlag_OutsideSchedule_MatchSucceeds()
    {
        await using var fx = await Fixture.CreateAsync(ClosedUtc, isGm: false, unlimitedBattlefield: true);
        var (ok, _) = await fx.Match.StartMatchAsync("p1");
        Assert.True(ok);
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public BattlefieldMatchService Match { get; }
        private readonly SqliteConnection _conn;
        private readonly ServiceProvider _sp;

        private Fixture(SqliteConnection conn, ServiceProvider sp, BattlefieldMatchService match)
        {
            _conn = conn;
            _sp = sp;
            Match = match;
        }

        public static async Task<Fixture> CreateAsync(DateTimeOffset utc, bool isGm, bool unlimitedBattlefield)
        {
            var conn = new SqliteConnection("Data Source=:memory:");
            await conn.OpenAsync();
            var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(conn).Options;
            var db = new XiuxianDbContext(options);
            await db.Database.EnsureCreatedAsync();
            var flags = new PlayerFlagsState { BasicRootChosen = true, IsGm = isGm };
            if (unlimitedBattlefield)
                flags.GmUnlimitedRuns.Add(GmOpsConstants.RunBattlefield);
            db.Players.Add(new PlayerEntity
            {
                WxId = "p1",
                NickName = "战士",
                Level = 200,
                PotConstitution = 5000,
                PotStrength = 5000,
                PotEndurance = 5000,
                PotAgility = 5000,
                PlayerFlagsJson = System.Text.Json.JsonSerializer.Serialize(flags),
            });
            await db.SaveChangesAsync();

            var config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
            await config.LoadAsync();
            var services = new ServiceCollection();
            services.AddSingleton<IBattlefieldClock>(new FixedBfClock(utc));
            services.AddSingleton(new BattlefieldMatchStateStore());
            services.AddSingleton(config);
            services.AddSingleton(db);
            services.AddSingleton<IRealtimeCombatService, FakeCombat>();
            services.AddSingleton<IPlayerActivityService, FakePlayerActivityService>();
            services.AddSingleton<IWeChatSender, FakeWeChatSender>();
            services.AddSingleton<BattlefieldAiPlayerFactory>();
            services.AddSingleton<BattlefieldCombatStateStore>();
            services.AddSingleton<IBattlefieldCombatRandom, SystemBattlefieldCombatRandom>();
            BattlefieldCombatTestServices.AddCombatStack(services);
            services.AddScoped<BattlefieldMatchService>();
            var sp = services.BuildServiceProvider();
            return new Fixture(conn, sp, sp.GetRequiredService<BattlefieldMatchService>());
        }

        public async ValueTask DisposeAsync()
        {
            await _sp.DisposeAsync();
            await _conn.DisposeAsync();
        }
    }

    private sealed class FixedBfClock(DateTimeOffset utc) : IBattlefieldClock
    {
        public DateTimeOffset UtcNow => utc;
    }

    private sealed class FakeCombat : IRealtimeCombatService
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
