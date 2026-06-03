using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.RunRing;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class RunRingPhase28AConfigTests
{
    [Fact]
    public void RunRing_Config_Has28AFields()
    {
        var cfg = LoadRunRing();
        Assert.Equal(91, cfg.MinPlayerLevel);
        Assert.Equal(1, cfg.WeeklyResetChances);
        Assert.False(cfg.ResetChanceCarriesOver);
        Assert.Equal("level_percent", cfg.RewardCurveMode);
        Assert.Equal(2_000_000, cfg.HundredRingLingshi.Level91);
        Assert.Equal(20_000_000, cfg.HundredRingLingshi.Level360);
        Assert.Equal(20_000_000, cfg.HundredRingLingshi.Level361Plus);
        Assert.Equal(100_000_000, cfg.Level361PlusCultivationPerHundred);
        Assert.Equal(6, cfg.HundredRingExpPercentTiers.Count);
        Assert.Equal(200, cfg.HundredRingExpPercentTiers.First(t => t.MinLevel == 91).PercentOfLevelExp);
    }

    private static RunRingConfigFile LoadRunRing()
    {
        var path = Path.Combine(RepoPaths.FindGameConfigDir(), "run_ring.json");
        return JsonSerializer.Deserialize<RunRingConfigFile>(File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
    }
}

public sealed class RunRingPhase28ARewardTests : IAsyncLifetime
{
    private GameConfigStore _config = null!;

    public async Task InitializeAsync()
    {
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public void HundredRing_Stones_Level91_TotalAbout2M()
    {
        var sum = SumStones(91, 0);
        Assert.InRange(sum, 1_990_000, 2_010_000);
    }

    [Fact]
    public void HundredRing_Stones_Level360_TotalAbout20M()
    {
        var sum = SumStones(360, 0);
        Assert.InRange(sum, 19_900_000, 20_100_000);
    }

    [Fact]
    public void HundredRing_Stones_Level361_TotalAbout20M()
    {
        var sum = SumStones(361, 0);
        Assert.InRange(sum, 19_900_000, 20_100_000);
    }

    [Fact]
    public void HundredRing_Cultivation_Level361_Fixed1Billion()
    {
        var sum = SumCult(361, 0);
        Assert.InRange(sum, 99_000_000, 101_000_000);
    }

    [Fact]
    public void HundredRing_Cultivation_Level120_About200PercentExpToNext()
    {
        var need = _config.GetExpToNext(120);
        var sum = SumCult(120, 0);
        Assert.InRange(sum, (long)(need * 1.95), (long)(need * 2.05));
    }

    [Fact]
    public void HundredRing_Cultivation_Level180_About100PercentExpToNext()
    {
        var need = _config.GetExpToNext(180);
        var sum = SumCult(180, 0);
        Assert.InRange(sum, (long)(need * 0.95), (long)(need * 1.05));
    }

    [Fact]
    public void HundredRing_Cultivation_Level350_About20PercentExpToNext()
    {
        var need = _config.GetExpToNext(350);
        var sum = SumCult(350, 0);
        Assert.InRange(sum, (long)(need * 0.18), (long)(need * 0.22));
    }

    [Fact]
    public void SecondRun_Decay_Is50Percent()
    {
        var first = SumStones(91, 0);
        var second = SumStones(91, 1);
        Assert.InRange(second, (long)(first * 0.48), (long)(first * 0.52));
    }

    [Fact]
    public void ThirdRun_Decay_Is20Percent()
    {
        var first = SumStones(91, 0);
        var third = SumStones(91, 2);
        Assert.InRange(third, (long)(first * 0.18), (long)(first * 0.22));
    }

    private long SumStones(int level, int runIndex)
    {
        var decay = runIndex < _config.RunRing.RewardDecay.Count
            ? _config.RunRing.RewardDecay[runIndex]
            : 0.2;
        long sum = 0;
        for (var ring = 1; ring <= _config.RunRing.RingsPerRun; ring++)
            sum += RunRingPhase28ARewardCalculator.ForRing(ring, level, decay, _config, _config.RunRing).Stone;
        return sum;
    }

    private long SumCult(int level, int runIndex)
    {
        var decay = runIndex < _config.RunRing.RewardDecay.Count
            ? _config.RunRing.RewardDecay[runIndex]
            : 0.2;
        long sum = 0;
        for (var ring = 1; ring <= _config.RunRing.RingsPerRun; ring++)
            sum += RunRingPhase28ARewardCalculator.ForRing(ring, level, decay, _config, _config.RunRing).Cult;
        return sum;
    }
}

public sealed class RunRingPhase28AGateTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
    private RunRingService _svc = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        _svc = new RunRingService(_db, _config);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Level90_ShowRunRing_Rejected()
    {
        await SeedAsync(90);
        var text = await _svc.ShowRunRingAsync("u1");
        Assert.Contains("91级方可接取跑环", text);
    }

    [Fact]
    public async Task Level91_ShowRunRing_Allowed()
    {
        await SeedAsync(91);
        var text = await _svc.ShowRunRingAsync("u1");
        Assert.Contains("=====🧙跑环🧙=====", text);
        Assert.Contains("本周重置机会", text);
    }

    private async Task SeedAsync(int level)
    {
        _db.Players.Add(new PlayerEntity
        {
            WxId = "u1",
            NickName = "test",
            Level = level,
            MaxMapUnlocked = 10,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync();
    }
}

public sealed class RunRingPhase28AResetTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
    private RunRingService _svc = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        _svc = new RunRingService(_db, _config);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Reset_WeeklyChance_SucceedsThenFails()
    {
        await SeedWithProgressAsync();
        var (ok1, _) = await _svc.ResetRunRingAsync("u1");
        Assert.True(ok1);
        var (ok2, reply2) = await _svc.ResetRunRingAsync("u1");
        Assert.False(ok2);
        Assert.Contains("已使用", reply2);
    }

    [Fact]
    public async Task Reset_ReturnsToRing1_AndClearsMilestoneClaim()
    {
        await SeedWithProgressAsync();
        var p = await _db.Players.FirstAsync(x => x.WxId == "u1");
        var state = RunRingStateHelper.Load(p);
        state.MilestoneClaims.Add(new RunRingStateHelper.RunRingMilestoneClaim { RunIndex = 0, Ring = 50 });
        state.CurrentRing = 55;
        RunRingStateHelper.Save(p, state);
        await _db.SaveChangesAsync();

        var (ok, _) = await _svc.ResetRunRingAsync("u1");
        Assert.True(ok);
        p = await _db.Players.FirstAsync(x => x.WxId == "u1");
        state = RunRingStateHelper.Load(p);
        Assert.Equal(1, state.CurrentRing);
        Assert.DoesNotContain(state.MilestoneClaims, c => c is { RunIndex: 0, Ring: 50 });
    }

    [Fact]
    public async Task NewWeek_RefreshesResetChance()
    {
        await SeedWithProgressAsync();
        var p = await _db.Players.FirstAsync(x => x.WxId == "u1");
        var state = RunRingStateHelper.Load(p);
        state.WeeklyResetUsed = true;
        state.WeekKey = "1999-W01";
        RunRingStateHelper.Save(p, state);
        await _db.SaveChangesAsync();

        var panel = await _svc.ShowRunRingAsync("u1");
        Assert.Contains("重置机会：1/1", panel);
    }

    private async Task SeedWithProgressAsync()
    {
        _db.Players.Add(new PlayerEntity
        {
            WxId = "u1",
            NickName = "test",
            Level = 95,
            MaxMapUnlocked = 10,
            RunRingJson = JsonSerializer.Serialize(new RunRingStateHelper.RunRingState
            {
                WeekKey = $"{DateTime.UtcNow.AddHours(8).Year}-W{System.Globalization.ISOWeek.GetWeekOfYear(DateTime.UtcNow.AddHours(8)):D2}",
                CurrentRing = 10,
                TaskType = "free",
                CurrentTaskDesc = "拜访",
                ClientName = "测试",
                SubmitHint = "提交"
            }),
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync();
    }
}
