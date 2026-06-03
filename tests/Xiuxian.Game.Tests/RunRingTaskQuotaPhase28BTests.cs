using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.RunRing;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class RunRingTaskQuotaPhase28BTests
{
    [Fact]
    public void Planner_Generates_100_Rings()
    {
        var q = LoadQuotas();
        var plan = RunRingTaskQuotaService.BuildPlan(120, 0, q);
        Assert.Equal(100, plan.Categories.Count);
    }

    [Fact]
    public void Planner_Explore_AtLeastOnce_AndWithinMax()
    {
        var q = LoadQuotas();
        var plan = RunRingTaskQuotaService.BuildPlan(187, 0, q);
        var n = plan.Categories.Count(c =>
            c.Equals(RunRingTaskCategories.ExploreOnce, StringComparison.OrdinalIgnoreCase));
        Assert.InRange(n, 1, q.Per100RingLimits["explore_once"].Max);
    }

    [Fact]
    public void Planner_Taofa_Within_2_5()
    {
        var q = LoadQuotas();
        var plan = RunRingTaskQuotaService.BuildPlan(150, 0, q);
        var n = plan.Categories.Count(c =>
            c.Equals(RunRingTaskCategories.MapTaofa, StringComparison.OrdinalIgnoreCase));
        Assert.InRange(n, 2, 5);
    }

    [Fact]
    public void Planner_Equipment_Max_5()
    {
        var q = LoadQuotas();
        var plan = RunRingTaskQuotaService.BuildPlan(187, 0, q);
        var n = plan.Categories.Count(c =>
            c.Equals(RunRingTaskCategories.SubmitEquipmentByRealm, StringComparison.OrdinalIgnoreCase));
        Assert.InRange(n, 1, 5);
    }

    [Fact]
    public void Planner_Level91_160_FlowersAndBound_1_2()
    {
        var q = LoadQuotas();
        var plan = RunRingTaskQuotaService.BuildPlan(120, 0, q);
        var total = plan.Categories.Count(c =>
            c.Equals(RunRingTaskCategories.Flowers, StringComparison.OrdinalIgnoreCase) ||
            c.Equals(RunRingTaskCategories.BoundTianjing, StringComparison.OrdinalIgnoreCase));
        Assert.InRange(total, 1, 2);
    }

    [Fact]
    public void Planner_Level281_Plus_FlowersAndBound_4_8()
    {
        var q = LoadQuotas();
        var plan = RunRingTaskQuotaService.BuildPlan(300, 0, q);
        var total = plan.Categories.Count(c =>
            c.Equals(RunRingTaskCategories.Flowers, StringComparison.OrdinalIgnoreCase) ||
            c.Equals(RunRingTaskCategories.BoundTianjing, StringComparison.OrdinalIgnoreCase));
        Assert.InRange(total, 4, 8);
    }

    [Fact]
    public void Round3_MaterialMode_Max_ReturnsFullCount()
    {
        var q = LoadQuotas();
        var scaled = RunRingTaskQuotaService.ScaleMaterialCount(10, 2, q);
        Assert.Equal(10, scaled);
    }

    [Fact]
    public void Round2_Has_Higher_QuotaBias_Than_Round1()
    {
        var q = LoadQuotas();
        Assert.True(RunRingTaskQuotaService.QuotaBias(q, 1) > RunRingTaskQuotaService.QuotaBias(q, 0));
    }

    [Fact]
    public async Task BoundTianjing_Insufficient_Does_Not_Deduct()
    {
        var (svc, db) = RunRing28BTestHost.Create();
        var state = new RunRingStateHelper.RunRingState
        {
            WeekKey = RunRing28BTestHost.CurrentWeekKey(),
            TaskType = RunRingTaskTypes.SubmitBoundTianjing,
            NeedCount = 100,
            CurrentTaskDesc = "天晶",
            ClientName = "c",
            SubmitHint = "提交"
        };
        var wx = RunRing28BTestHost.SeedPlayer(db, svc, 95, runRingJson: System.Text.Json.JsonSerializer.Serialize(state), boundTianJing: 10);
        var (ok, _) = await svc.SubmitRunRingAsync(wx);
        Assert.False(ok);
        var p = await db.Players.FirstAsync(x => x.WxId == wx);
        Assert.Equal(10, p.BoundTianJing);
    }

    [Fact]
    public async Task SpeedToken_Submit_Completes_When_In_Inventory()
    {
        var (svc, db) = RunRing28BTestHost.Create();
        var state = new RunRingStateHelper.RunRingState
        {
            WeekKey = RunRing28BTestHost.CurrentWeekKey(),
            TaskType = RunRingTaskTypes.SubmitSpeedToken,
            ItemKey = "speed_token",
            NeedCount = 1,
            CurrentTaskDesc = "速通",
            ClientName = "c",
            SubmitHint = "提交"
        };
        var wx = RunRing28BTestHost.SeedPlayer(db, svc, 95, runRingJson: System.Text.Json.JsonSerializer.Serialize(state),
            inventoryJson: """{"speed_token":2}""");
        var (ok, _) = await svc.SubmitRunRingAsync(wx);
        Assert.True(ok);
        var p = await db.Players.FirstAsync(x => x.WxId == wx);
        var inv = Xiuxian.Game.Core.Inventory.InventoryHelper.Parse(p.InventoryJson);
        Assert.Equal(1, Xiuxian.Game.Core.Inventory.InventoryHelper.Get(inv, "speed_token"));
    }

    [Fact]
    public async Task LifeSkillBook_Submit_Completes()
    {
        var (svc, db) = RunRing28BTestHost.Create();
        var state = new RunRingStateHelper.RunRingState
        {
            WeekKey = RunRing28BTestHost.CurrentWeekKey(),
            TaskType = RunRingTaskTypes.SubmitItem,
            ItemKey = "life_skill_book_herb",
            NeedCount = 1,
            CurrentTaskDesc = "技能书",
            ClientName = "c",
            SubmitHint = "提交"
        };
        var wx = RunRing28BTestHost.SeedPlayer(db, svc, 95, runRingJson: System.Text.Json.JsonSerializer.Serialize(state),
            inventoryJson: """{"life_skill_book_herb":1}""");
        var (ok, _) = await svc.SubmitRunRingAsync(wx);
        Assert.True(ok);
        var p = await db.Players.FirstAsync(x => x.WxId == wx);
        var inv = Xiuxian.Game.Core.Inventory.InventoryHelper.Parse(p.InventoryJson);
        Assert.Equal(0, Xiuxian.Game.Core.Inventory.InventoryHelper.Get(inv, "life_skill_book_herb"));
    }

    [Fact]
    public void OldPlayer_EmptyPlan_DoesNotCrash_On_Show()
    {
        var (svc, db) = RunRing28BTestHost.Create();
        var wk = RunRing28BTestHost.CurrentWeekKey();
        var wx = RunRing28BTestHost.SeedPlayer(db, svc, 95,
            runRingJson: $$"""{"weekKey":"{{wk}}","currentRing":3,"taskType":"free","currentTaskDesc":"x","clientName":"c","submitHint":"h"}""");
        var text = svc.ShowRunRingAsync(wx).GetAwaiter().GetResult();
        Assert.Contains("跑环", text);
    }

    private static RunRingTaskQuotasConfigFile LoadQuotas()
    {
        var cfg = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        cfg.LoadAsync().GetAwaiter().GetResult();
        return cfg.RunRingTaskQuotas;
    }
}
