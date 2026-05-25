using Xiuxian.Game.Core.Hosted;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class ScheduleIntervalEvaluatorTests
{
    [Fact]
    public void ShouldRun_FirstTime_AlwaysTrue()
    {
        Assert.True(ScheduleIntervalEvaluator.ShouldRun(15, "worldBoss", DateTimeOffset.UtcNow, new Dictionary<string, DateTimeOffset>()));
    }

    [Fact]
    public void ShouldRun_BeforeInterval_False()
    {
        var now = DateTimeOffset.UtcNow;
        var last = new Dictionary<string, DateTimeOffset>(StringComparer.OrdinalIgnoreCase)
        {
            ["worldBoss"] = now.AddMinutes(-5)
        };
        Assert.False(ScheduleIntervalEvaluator.ShouldRun(15, "worldBoss", now, last));
    }

    [Fact]
    public void ShouldRun_AfterInterval_True()
    {
        var now = DateTimeOffset.UtcNow;
        var last = new Dictionary<string, DateTimeOffset>(StringComparer.OrdinalIgnoreCase)
        {
            ["worldBoss"] = now.AddMinutes(-16)
        };
        Assert.True(ScheduleIntervalEvaluator.ShouldRun(15, "worldBoss", now, last));
    }
}
