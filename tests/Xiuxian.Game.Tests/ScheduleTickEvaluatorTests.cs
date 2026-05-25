using Xunit;
using Xiuxian.Game.Core.Hosted;

namespace Xiuxian.Game.Tests;

public sealed class ScheduleTickEvaluatorTests
{
    [Fact]
    public void ShouldFire_MatchingMinute_ReturnsTrue()
    {
        var cn = new DateTime(2026, 5, 25, 20, 0, 0);
        Assert.True(ScheduleTickEvaluator.ShouldFire(-1, 20, 0, true, "k", cn, "2026-05-25", new Dictionary<string, string>()));
    }

    [Fact]
    public void ShouldFire_AlreadyFiredToday_ReturnsFalse()
    {
        var cn = new DateTime(2026, 5, 25, 20, 0, 0);
        var state = new Dictionary<string, string> { ["k"] = "2026-05-25" };
        Assert.False(ScheduleTickEvaluator.ShouldFire(-1, 20, 0, true, "k", cn, "2026-05-25", state));
    }

    [Fact]
    public void ShouldFire_WrongWeekday_ReturnsFalse()
    {
        var cn = new DateTime(2026, 5, 25, 20, 0, 0); // Sunday = 0
        Assert.False(ScheduleTickEvaluator.ShouldFire(6, 20, 0, true, "k", cn, "2026-05-25", new Dictionary<string, string>()));
    }
}
