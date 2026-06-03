using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.SpiritualRoot;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class SpiritualRootGmPhase27ATests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
    private SpiritualRootGmOps _gm = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        _gm = new SpiritualRootGmOps(_db, _config, NullLogger<SpiritualRootGmOps>.Instance);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task GmAptitude_ClampsTo100()
    {
        await SeedGmAndTargetAsync();
        var (ok, _) = await _gm.AdjustAptitudeAsync("gm1", "wx1", "设置", 150, default);
        Assert.True(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        Assert.Equal(100, SpiritualRootGameplayStateHelper.Load(PlayerFlagsHelper.Load(p)).RootAptitude);
    }

    [Fact]
    public async Task GmRoot_ClearResetsState()
    {
        await SeedGmAndTargetAsync();
        var target = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var flags = PlayerFlagsHelper.Load(target);
        var st = SpiritualRootGameplayStateHelper.Load(flags);
        st.BaseRoot = "earth";
        st.BaseRootLocked = true;
        st.LearnedSkills.Add("dust_ion");
        PlayerFlagsHelper.Save(target, flags);
        await _db.SaveChangesAsync();
        var (ok, _) = await _gm.AdjustRootAsync("gm1", "wx1", "清除", null, default);
        Assert.True(ok);
        target = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        st = SpiritualRootGameplayStateHelper.Load(PlayerFlagsHelper.Load(target));
        Assert.Null(st.BaseRoot);
        Assert.False(st.BaseRootLocked);
        Assert.Empty(st.LearnedSkills);
    }

    [Fact]
    public async Task GmSkill_SetsLevel()
    {
        await SeedGmAndTargetAsync();
        var (ok, reply) = await _gm.AdjustSkillAsync("gm1", "wx1", "尘界离子", "等级", 5, default);
        Assert.True(ok);
        Assert.Contains("Lv.5", reply);
    }

    [Fact]
    public async Task GmSkill_ClampsLevelTo10()
    {
        await SeedGmAndTargetAsync();
        var (ok, _) = await _gm.AdjustSkillAsync("gm1", "wx1", "麒麟", "等级", 99, default);
        Assert.True(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var st = SpiritualRootGameplayStateHelper.Load(PlayerFlagsHelper.Load(p));
        var sk = _config.SpiritualRootSkills.Skills.First(s => s.DisplayName == "麒麟");
        Assert.Equal(10, st.SkillLevels[sk.SkillKey]);
    }

    [Fact]
    public async Task Gm_RequiresGmFlag()
    {
        await SeedGmAndTargetAsync(isGm: false);
        var (ok, reply) = await _gm.AdjustAptitudeAsync("wx1", "wx1", "设置", 10, default);
        Assert.False(ok);
        Assert.Contains("GM", reply);
    }

    private async Task SeedGmAndTargetAsync(bool isGm = true)
    {
        _db.Players.Add(new PlayerEntity
        {
            WxId = "gm1",
            NickName = "GM",
            Level = 100,
            RealmName = "觉醒境",
            PlayerFlagsJson = isGm ? """{"isGm":true}""" : "{}",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        _db.Players.Add(new PlayerEntity
        {
            WxId = "wx1",
            NickName = "test",
            Level = 100,
            RealmName = "觉醒境",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync();
    }
}
