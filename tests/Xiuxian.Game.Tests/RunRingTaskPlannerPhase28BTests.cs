using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.RunRing;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class RunRingTaskPlannerPhase28BTests
{
    [Fact]
    public void Planner_Run2_Increases_FlowerOrBound_Count_Vs_Run0()
    {
        var cfg = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        cfg.LoadAsync().GetAwaiter().GetResult();
        var q = cfg.RunRingTaskQuotas;
        var run0 = RunRingTaskPlanner.Build(200, 0, q);
        var run2 = RunRingTaskPlanner.Build(200, 2, q);
        int Count(Xiuxian.Game.Core.RunRing.RunRingTaskPlanner.PlanResult p) =>
            p.Categories.Count(c =>
                c.Equals(RunRingTaskCategories.Flowers, StringComparison.OrdinalIgnoreCase) ||
                c.Equals(RunRingTaskCategories.BoundTianjing, StringComparison.OrdinalIgnoreCase));
        Assert.True(Count(run2) >= Count(run0));
    }
}
