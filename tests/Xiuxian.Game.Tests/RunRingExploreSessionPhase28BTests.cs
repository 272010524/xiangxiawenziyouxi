using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Core.RunRing;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class RunRingExploreSessionPhase28BTests
{
    [Fact]
    public async Task OldExplore_Before_Task_Does_Not_Complete()
    {
        var (svc, db) = RunRing28BTestHost.Create();
        var nascent = JsonSerializer.Serialize(new { exploresToday = 3 });
        var state = new RunRingStateHelper.RunRingState
        {
            WeekKey = RunRing28BTestHost.CurrentWeekKey(),
            TaskType = RunRingTaskTypes.ExploreOnce,
            ExploreBaselineExploresToday = 3,
            CurrentTaskDesc = "探索",
            ClientName = "c",
            SubmitHint = "探索"
        };
        var wx = RunRing28BTestHost.SeedPlayer(db, svc, 95, runRingJson: JsonSerializer.Serialize(state), nascentJson: nascent);
        await svc.RecordExploreAsync(wx);
        var p = await db.Players.FirstAsync(x => x.WxId == wx);
        var s = RunRingStateHelper.Load(p);
        Assert.False(s.ExploreDone);
    }

    [Fact]
    public async Task NewExplore_After_Task_Completes()
    {
        var (svc, db) = RunRing28BTestHost.Create();
        var nascent = JsonSerializer.Serialize(new { exploresToday = 2 });
        var state = new RunRingStateHelper.RunRingState
        {
            WeekKey = RunRing28BTestHost.CurrentWeekKey(),
            TaskType = RunRingTaskTypes.ExploreOnce,
            ExploreBaselineExploresToday = 2,
            CurrentTaskDesc = "探索",
            ClientName = "c",
            SubmitHint = "探索"
        };
        var wx = RunRing28BTestHost.SeedPlayer(db, svc, 95, runRingJson: JsonSerializer.Serialize(state), nascentJson: nascent);
        var p = await db.Players.FirstAsync(x => x.WxId == wx);
        p.NascentSoulJson = JsonSerializer.Serialize(new { exploresToday = 3 });
        await db.SaveChangesAsync();
        await svc.RecordExploreAsync(wx);
        p = await db.Players.FirstAsync(x => x.WxId == wx);
        Assert.True(RunRingStateHelper.Load(p).ExploreDone);
    }
}
