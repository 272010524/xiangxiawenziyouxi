using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Abstractions.SpiritRoot;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.SpiritualRoot;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class SpiritualSkillPhase27ATests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
    private ISpiritualRootGameplayService _service = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        _service = new SpiritualRootGameplayService(_db, _config);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task LearnSkill_UnlockAt121_ForSecondVariantSkill()
    {
        await SeedAsync("wx1", level: 120);
        await _service.ChooseBaseRootAsync("wx1", "土系");
        await _service.ChooseVariantRootAsync("wx1", "雷");
        var (ok, reply) = await _service.LearnSkillAsync("wx1", "递归抹除");
        Assert.False(ok);
        Assert.Contains("121", reply);
    }

    [Fact]
    public async Task LearnSkill_SucceedsAt121_AfterVariantAt91()
    {
        await SeedAsync("wx1", level: 91);
        await _service.ChooseBaseRootAsync("wx1", "土系");
        await _service.ChooseVariantRootAsync("wx1", "雷");
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        p.Level = 121;
        await _db.SaveChangesAsync();
        var (ok, _) = await _service.LearnSkillAsync("wx1", "递归抹除");
        Assert.True(ok);
    }

    [Fact]
    public async Task LearnSkill_RejectsDivineSkill()
    {
        await SeedAsync("wx1", level: 200);
        await _service.ChooseBaseRootAsync("wx1", "土系");
        var (ok, reply) = await _service.LearnSkillAsync("wx1", "神避");
        Assert.False(ok);
        Assert.Contains("神技学习后续开放", reply);
    }

    [Fact]
    public async Task ShowSkills_DisplaysDamageBreakdown()
    {
        await SeedAsync("wx1", level: 10);
        await _service.ChooseBaseRootAsync("wx1", "土系");
        var text = await _service.ShowSkillsAsync("wx1");
        Assert.Contains("展示", text);
        Assert.Contains("暂未接入实战伤害", text);
        Assert.Contains("尘界离子", text);
        Assert.Contains("110%", text);
    }

    [Fact]
    public async Task ShowSkills_HidesBaseSkillsWhenVariantActive()
    {
        await SeedAsync("wx1", level: 95);
        await _service.ChooseBaseRootAsync("wx1", "土系");
        await _service.ChooseVariantRootAsync("wx1", "雷");
        var text = await _service.ShowSkillsAsync("wx1");
        Assert.DoesNotContain("尘界离子", text);
        Assert.Contains("麒麟", text);
    }

    private async Task SeedAsync(string wxId, int level)
    {
        _db.Players.Add(new PlayerEntity
        {
            WxId = wxId,
            NickName = wxId,
            Level = level,
            RealmName = "觉醒境",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync();
    }
}
