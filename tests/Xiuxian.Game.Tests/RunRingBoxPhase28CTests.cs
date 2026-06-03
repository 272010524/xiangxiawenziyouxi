using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Abstractions.RunRing;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.RunRing;
using Xiuxian.Game.Core.SpiritualRoot;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;
using static Xiuxian.Game.Core.RunRing.RunRingBoxStateHelper;

namespace Xiuxian.Game.Tests;

public sealed class RunRingBoxPhase28CTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
    private IRunRingBoxService _boxes = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        Assert.True(_config.IsRunRingBoxesActive);
        _boxes = new RunRingBoxService(_db, _config);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Home_ShowsCountsWeeklyGuaranteeAndDailyXianqi()
    {
        await SeedAsync("wx1", qiankun: 2, hongmeng: 3);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var flags = PlayerFlagsHelper.Load(p);
        var st = Load(flags);
        st.WeeklyResetKey = GetWeekKey();
        st.WeeklyHongmengOpened = 4;
        st.HongmengGuaranteeCounter = 2;
        st.HongmengXianqiDailyResetKey = GetDayKey();
        st.HongmengXianqiDailyUsed = true;
        Save(flags, st);
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();

        var text = await _boxes.ShowBoxHomeAsync("wx1");
        Assert.Contains("乾坤宝盒：2", text);
        Assert.Contains("鸿蒙宝盒：3", text);
        Assert.Contains("本周鸿蒙已开：4/10", text);
        Assert.Contains("还差 3 次", text);
        Assert.Contains("已使用", text);
        Assert.Contains("使用乾坤宝盒", text);
    }

    [Fact]
    public async Task OpenQiankun_ConsumesOneAndRewards()
    {
        await SeedAsync("wx1", qiankun: 1);
        var (ok, reply) = await _boxes.OpenQiankunBoxAsync("wx1", 1);
        Assert.True(ok);
        Assert.Contains("乾坤宝盒", reply);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        Assert.Equal(0, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "qiankun_box"));
    }

    [Fact]
    public async Task OpenQiankun_Insufficient_FailsWithoutDeduct()
    {
        await SeedAsync("wx1", qiankun: 0);
        var (ok, _) = await _boxes.OpenQiankunBoxAsync("wx1", 1);
        Assert.False(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        Assert.Equal(0, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "qiankun_box"));
    }

    [Fact]
    public async Task OpenQiankun_Batch5_Succeeds()
    {
        await SeedAsync("wx1", qiankun: 5);
        var (ok, _) = await _boxes.OpenQiankunBoxAsync("wx1", 5);
        Assert.True(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        Assert.Equal(0, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "qiankun_box"));
    }

    [Fact]
    public async Task OpenHongmeng_ConsumesOneAndRewards()
    {
        await SeedAsync("wx1", hongmeng: 1);
        var (ok, reply) = await _boxes.OpenHongmengBoxAsync("wx1", 1);
        Assert.True(ok);
        Assert.Contains("鸿蒙宝盒", reply);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        Assert.Equal(0, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "hongmeng_box"));
        Assert.Equal(1, Load(PlayerFlagsHelper.Load(p)).WeeklyHongmengOpened);
    }

    [Fact]
    public async Task OpenHongmeng_Insufficient_FailsWithoutDeduct()
    {
        await SeedAsync("wx1", hongmeng: 0);
        var (ok, _) = await _boxes.OpenHongmengBoxAsync("wx1", 1);
        Assert.False(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        Assert.Equal(0, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "hongmeng_box"));
    }

    [Fact]
    public async Task OpenHongmeng_WeeklyCap10()
    {
        await SeedAsync("wx_cap", hongmeng: 20);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx_cap");
        var flags = PlayerFlagsHelper.Load(p);
        var st = Load(flags);
        st.WeeklyResetKey = GetWeekKey();
        st.WeeklyHongmengOpened = 10;
        Save(flags, st);
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();
        var (ok, _) = await _boxes.OpenHongmengBoxAsync("wx_cap", 1);
        Assert.False(ok);
        p = await _db.Players.FirstAsync(x => x.WxId == "wx_cap");
        Assert.Equal(20, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "hongmeng_box"));
    }

    [Fact]
    public async Task OpenHongmeng_BatchExceedsWeekly_FailsWholeOrder()
    {
        await SeedAsync("wx_batch", hongmeng: 5);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx_batch");
        var flags = PlayerFlagsHelper.Load(p);
        var st = Load(flags);
        st.WeeklyResetKey = GetWeekKey();
        st.WeeklyHongmengOpened = 8;
        Save(flags, st);
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();
        var (ok, _) = await _boxes.OpenHongmengBoxAsync("wx_batch", 5);
        Assert.False(ok);
        p = await _db.Players.FirstAsync(x => x.WxId == "wx_batch");
        Assert.Equal(5, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "hongmeng_box"));
        Assert.Equal(8, Load(PlayerFlagsHelper.Load(p)).WeeklyHongmengOpened);
    }

    [Fact]
    public async Task OpenHongmeng_FifthGivesXianqi()
    {
        await SeedAsync("wx1", hongmeng: 5);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var flags = PlayerFlagsHelper.Load(p);
        var st = Load(flags);
        st.HongmengGuaranteeCounter = 4;
        Save(flags, st);
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();
        var (ok, reply) = await _boxes.OpenHongmengBoxAsync("wx1", 1);
        Assert.True(ok);
        Assert.Contains("保底", reply);
        p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        Assert.True(InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "hongmeng_xianqi") >= 1);
        Assert.Equal(0, Load(PlayerFlagsHelper.Load(p)).HongmengGuaranteeCounter);
    }

    [Fact]
    public async Task OpenHongmeng_Batch5_OneGuarantee()
    {
        await SeedAsync("wx1", hongmeng: 5);
        var (ok, reply) = await _boxes.OpenHongmengBoxAsync("wx1", 5);
        Assert.True(ok);
        Assert.Contains("保底", reply);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        Assert.Equal(1, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "hongmeng_xianqi"));
    }

    [Fact]
    public async Task OpenHongmeng_Batch10_TwoGuarantees()
    {
        await SeedAsync("wx1", hongmeng: 10);
        var (ok, reply) = await _boxes.OpenHongmengBoxAsync("wx1", 10);
        Assert.True(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        Assert.Equal(2, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "hongmeng_xianqi"));
        Assert.Equal(10, Load(PlayerFlagsHelper.Load(p)).WeeklyHongmengOpened);
    }

    [Fact]
    public async Task WeeklyReset_ClearsHongmengOpened()
    {
        await SeedAsync("wx1", hongmeng: 1);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var flags = PlayerFlagsHelper.Load(p);
        var st = Load(flags);
        st.WeeklyResetKey = "2020-W01";
        st.WeeklyHongmengOpened = 10;
        Save(flags, st);
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();
        var text = await _boxes.ShowBoxHomeAsync("wx1");
        Assert.Contains("0/10", text);
    }

    [Fact]
    public void SpiritualSkillBook_AddsExp_WhenLearned()
    {
        var p = new PlayerEntity { WxId = "t", Level = 100, InventoryJson = "[]" };
        var flags = PlayerFlagsHelper.Load(p);
        var st = SpiritualRootGameplayStateHelper.Load(flags);
        st.LearnedSkills.Add("dust_ion");
        st.SkillExp["dust_ion"] = 5;
        PlayerFlagsHelper.Save(p, flags);
        var msg = RunRingBoxRewardApplier.ApplySpiritualSkillExp(p, 10, _config);
        Assert.Contains("熟练度经验+10", msg);
        st = SpiritualRootGameplayStateHelper.Load(PlayerFlagsHelper.Load(p));
        Assert.Equal(15, st.SkillExp["dust_ion"]);
    }

    [Fact]
    public void SpiritualSkillBook_NoLearned_FallbackItem()
    {
        var p = new PlayerEntity { WxId = "t", Level = 100, InventoryJson = "[]" };
        var msg = RunRingBoxRewardApplier.ApplySpiritualSkillExp(p, 10, _config);
        Assert.Contains("心法残卷", msg);
        Assert.Equal(1, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "xinfa_canjuan"));
    }

    [Fact]
    public void LifeSkillBook_Herb_Adds10()
    {
        var p = new PlayerEntity { WxId = "t", Level = 100, HerbLevel = 1, HerbExp = 0, InventoryJson = "[]" };
        var msg = RunRingBoxRewardApplier.ApplyLifeSkillExp(p, "herb", 10, _config);
        Assert.Contains("采药经验+10", msg);
        Assert.True(p.HerbExp > 0 || p.HerbLevel > 1);
    }

    private async Task SeedAsync(string wxId, int qiankun = 0, int hongmeng = 0, int xianqi = 0)
    {
        if (await _db.Players.AnyAsync(x => x.WxId == wxId))
            await _db.Players.Where(x => x.WxId == wxId).ExecuteDeleteAsync();
        var inv = new Dictionary<string, int>();
        if (qiankun > 0) inv["qiankun_box"] = qiankun;
        if (hongmeng > 0) inv["hongmeng_box"] = hongmeng;
        if (xianqi > 0) inv["hongmeng_xianqi"] = xianqi;
        _db.Players.Add(new PlayerEntity
        {
            WxId = wxId,
            NickName = wxId,
            Level = 100,
            Cultivation = 0,
            InventoryJson = InventoryHelper.Serialize(inv),
            PlayerFlagsJson = "{}",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync();
    }
}
