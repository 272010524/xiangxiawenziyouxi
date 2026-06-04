using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Abstractions.SpiritRoot;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.SpiritualRoot;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class SpiritualRootPhase27ATests : IAsyncLifetime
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
        Assert.True(_config.IsSpiritualRootGameplayActive);
        _service = new SpiritualRootGameplayService(_db, _config);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task ChooseBaseRoot_OnceOnly_AutoLearnsSkill()
    {
        await SeedAsync("wx1", level: 10);
        var (ok1, _) = await _service.ChooseBaseRootAsync("wx1", "土系");
        Assert.True(ok1);
        var (ok2, reply2) = await _service.ChooseBaseRootAsync("wx1", "金系");
        Assert.False(ok2);
        Assert.Contains("已选择", reply2);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var st = SpiritualRootGameplayStateHelper.Load(PlayerFlagsHelper.Load(p));
        Assert.Equal("earth", st.BaseRoot);
        Assert.Equal("base", st.ActiveRootType);
        Assert.True(st.BaseRootLocked);
        Assert.Contains("dust_ion", st.LearnedSkills);
    }

    [Fact]
    public async Task ChooseBaseRoot_SetsBasicRootChosen_AllowsAfkGate()
    {
        await SeedAsync("wx_afk", level: 1);
        var (ok, _) = await _service.ChooseBaseRootAsync("wx_afk", "金");
        Assert.True(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx_afk");
        var flags = PlayerFlagsHelper.Load(p);
        Assert.True(flags.BasicRootChosen);
        Assert.True(PlayerFlagsHelper.HasChosenBasicSpiritRoot(flags));
    }

    [Fact]
    public async Task ChooseBaseRoot_BlockedAfterVariant()
    {
        await SeedAsync("wx1", level: 95);
        await _service.ChooseBaseRootAsync("wx1", "土系");
        await _service.ChooseVariantRootAsync("wx1", "雷");
        var (ok, reply) = await _service.ChooseBaseRootAsync("wx1", "金系");
        Assert.False(ok);
        Assert.Contains("变异", reply);
    }

    [Fact]
    public async Task ChooseVariant_RequiresLevel91()
    {
        await SeedAsync("wx1", level: 90);
        await _service.ChooseBaseRootAsync("wx1", "土系");
        var (ok, reply) = await _service.ChooseVariantRootAsync("wx1", "雷");
        Assert.False(ok);
        Assert.Contains("91", reply);
    }

    [Fact]
    public async Task ChooseVariant_CoversBaseInDisplay()
    {
        await SeedAsync("wx1", level: 95);
        await _service.ChooseBaseRootAsync("wx1", "土系");
        var (ok, _) = await _service.ChooseVariantRootAsync("wx1", "雷");
        Assert.True(ok);
        var text = await _service.ShowRootAsync("wx1");
        Assert.Contains("覆盖", text);
        Assert.Contains("雷系", text);
    }

    [Fact]
    public async Task SpiritualRoot_DoesNotChangeCombatStats()
    {
        await SeedAsync("wx1", level: 95);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var before = AttributeCalculator.CalcCombatStats(p, _config);
        await _service.ChooseBaseRootAsync("wx1", "土系");
        await _service.ChooseVariantRootAsync("wx1", "雷");
        await _service.LearnSkillAsync("wx1", "麒麟");
        p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var after = AttributeCalculator.CalcCombatStats(p, _config);
        Assert.Equal(before.Atk, after.Atk);
        Assert.Equal(before.Hp, after.Hp);
    }

    [Fact]
    public async Task ShowRoot_IncludesRestraintChains()
    {
        await SeedAsync("wx1", level: 10);
        await _service.ChooseBaseRootAsync("wx1", "土系");
        var text = await _service.ShowRootAsync("wx1");
        Assert.Contains("只读", text);
        Assert.Contains("30%", text);
        Assert.Contains("10%", text);
    }

    private async Task SeedAsync(string wxId, int level = 1)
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
