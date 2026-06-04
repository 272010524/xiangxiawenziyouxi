using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Abstractions.Conquest;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Conquest;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class ConquestBeastPhase21BTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
    private IConquestBeastService _beast = null!;
    private IConquestTokenService _conquest = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        Assert.True(_config.IsConquestBeastActive);
        var beastSvc = new ConquestBeastService(_db, _config);
        _beast = beastSvc;
        var partStore = new ConquestBeastParticipationStore();
        var participation = new ConquestBeastParticipationService(_db, _config, partStore);
        _conquest = new ConquestTokenService(_db, _config, beastSvc, participation, NullLogger<ConquestTokenService>.Instance);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Battle_FailsWithoutMercenary()
    {
        await SeedAsync("wxb1", mercenary: 0);
        var (ok, reply) = await _beast.BattleViaMercenaryAsync("wxb1");
        Assert.False(ok);
        Assert.Contains("雇佣令", reply);
    }

    [Fact]
    public async Task UseMercenary_ConsumesOneAndBattles()
    {
        await SeedAsync("wxb2", mercenary: 2, level: 100);
        var (ok, reply) = await _conquest.UseMercenaryAsync("wxb2");
        Assert.True(ok, reply);
        Assert.Contains("自动结算", reply);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wxb2");
        Assert.Equal(1, ConquestTokenStateHelper.Load(PlayerFlagsHelper.Load(p)).MercenaryAvailable);
        var beast = ConquestBeastStateHelper.Load(PlayerFlagsHelper.Load(p));
        Assert.Single(beast.Records);
        Assert.Null(beast.ActiveBattleId);
    }

    [Fact]
    public async Task Win_GrantsReward_NoPetState()
    {
        await SeedAsync("wxb3", mercenary: 1, level: 200);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wxb3");
        var (ok, _) = await _conquest.UseMercenaryAsync("wxb3");
        Assert.True(ok);
        p = await _db.Players.FirstAsync(x => x.WxId == "wxb3");
        Assert.DoesNotContain("\"pets\"", p.PlayerFlagsJson, StringComparison.OrdinalIgnoreCase);
        Assert.Null(ConquestBeastStateHelper.Load(PlayerFlagsHelper.Load(p)).ActiveBattleId);
        var record = ConquestBeastStateHelper.Load(PlayerFlagsHelper.Load(p)).Records[0];
        Assert.True(record.Won);
        Assert.False(string.IsNullOrWhiteSpace(record.RewardSummary));
    }

    [Fact]
    public async Task Records_CappedAtTen()
    {
        await SeedAsync("wxb4", mercenary: 20, level: 300);
        for (var i = 0; i < 12; i++)
            await _conquest.UseMercenaryAsync("wxb4");
        var p = await _db.Players.FirstAsync(x => x.WxId == "wxb4");
        Assert.Equal(10, ConquestBeastStateHelper.Load(PlayerFlagsHelper.Load(p)).Records.Count);
    }

    [Fact]
    public async Task HigherTokenLevel_IncreasesBeastPower()
    {
        var p = new PlayerEntity
        {
            WxId = "calc1", NickName = "c", Level = 100,
            PotConstitution = 50, PotStrength = 50, PotEndurance = 50, PotAgility = 50
        };
        var (_, lowBeast) = ConquestBeastPowerCalculator.Calc(p, 1, _config.ConquestBeastRules, _config);
        var (_, highBeast) = ConquestBeastPowerCalculator.Calc(p, 10, _config.ConquestBeastRules, _config);
        Assert.True(highBeast > lowBeast);
    }

    [Fact]
    public async Task Failure_ConsumesMercenary_NoExtraPenalty()
    {
        await SeedAsync("wxb6", mercenary: 1, level: 1);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wxb6");
        var flags = PlayerFlagsHelper.Load(p);
        ConquestTokenStateHelper.Load(flags).TokenLevel = 10;
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();
        var (ok, reply) = await _conquest.UseMercenaryAsync("wxb6");
        Assert.True(ok);
        Assert.Contains("失败", reply);
        Assert.Contains("无额外惩罚", reply);
        p = await _db.Players.FirstAsync(x => x.WxId == "wxb6");
        Assert.Equal(0, ConquestTokenStateHelper.Load(PlayerFlagsHelper.Load(p)).MercenaryAvailable);
        var rec = ConquestBeastStateHelper.Load(PlayerFlagsHelper.Load(p)).Records[0];
        Assert.False(rec.Won);
    }

    [Fact]
    public async Task ZhengfaSummon_SameAsMercenaryGate()
    {
        await SeedAsync("wxb5", mercenary: 0);
        var (ok, _) = await _beast.BattleViaSummonAsync("wxb5");
        Assert.False(ok);
    }

    private async Task SeedAsync(string wxId, int mercenary = 1, int level = 91)
    {
        if (await _db.Players.AnyAsync(x => x.WxId == wxId)) return;
        _db.Players.Add(new PlayerEntity
        {
            WxId = wxId,
            NickName = wxId,
            Level = level,
            PotConstitution = 30,
            PotStrength = 30,
            PotEndurance = 30,
            PotAgility = 30,
            InventoryJson = "{}",
            PlayerFlagsJson = "{}",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync();
        var p = await _db.Players.FirstAsync(x => x.WxId == wxId);
        var flags = PlayerFlagsHelper.Load(p);
        var c = ConquestTokenStateHelper.Load(flags);
        c.DailyResetKey = ConquestTokenStateHelper.DailyKey(DateTimeOffset.UtcNow, _config.ConquestTokenRules.ResetHour);
        c.MercenaryAvailable = mercenary;
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();
    }
}
