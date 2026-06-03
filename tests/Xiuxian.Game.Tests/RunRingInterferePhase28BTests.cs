using System.Text.Json;
using Xiuxian.Game.Core.RunRing;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class RunRingInterferePhase28BTests
{
    [Fact]
    public async Task Interfere_Completes_Behavior_Without_Target_Effect()
    {
        var (svc, db) = RunRing28BTestHost.Create();
        var state = new RunRingStateHelper.RunRingState
        {
            WeekKey = RunRing28BTestHost.CurrentWeekKey(),
            CurrentRing = 1,
            TaskType = RunRingTaskTypes.DisturbOnce,
            CurrentTaskDesc = "干扰",
            ClientName = "c",
            SubmitHint = "干扰"
        };
        var wx = RunRing28BTestHost.SeedPlayer(db, svc, 95, runRingJson: JsonSerializer.Serialize(state));
        var (ok, reply) = await svc.RecordDisturbAsync(wx, "other");
        Assert.True(ok);
        Assert.Contains("无负面效果", reply);
    }

    [Fact]
    public async Task Interfere_5Minute_Cooldown_Blocks_Second_Attempt()
    {
        var (svc, db) = RunRing28BTestHost.Create();
        var state = new RunRingStateHelper.RunRingState
        {
            WeekKey = RunRing28BTestHost.CurrentWeekKey(),
            CurrentRing = 1,
            TaskType = RunRingTaskTypes.DisturbOnce,
            CurrentTaskDesc = "干扰",
            ClientName = "c",
            SubmitHint = "干扰",
            LastDisturbAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        };
        var wx = RunRing28BTestHost.SeedPlayer(db, svc, 95, runRingJson: JsonSerializer.Serialize(state));
        var (ok, reply) = await svc.RecordDisturbAsync(wx, null);
        Assert.False(ok);
        Assert.Contains("冷却", reply);
    }
}
