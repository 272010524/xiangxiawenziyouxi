using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.RunRing;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class RunRingPhase28BPlannerTests
{
    [Fact]
    public void Planner_100Rings_ContainsRequiredCategories()
    {
        var quotas = LoadQuotas();
        var plan = RunRingTaskPlanner.Build(120, 0, quotas);
        Assert.Equal(100, plan.Categories.Count);
        foreach (var req in quotas.RequiredCategoriesPer100Rings)
            Assert.Contains(req, plan.Categories, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void Planner_Run2_IncludesFlowersAndBound_WhenTierAllows()
    {
        var quotas = LoadQuotas();
        var plan2 = RunRingTaskPlanner.Build(200, 2, quotas);
        var flowers = plan2.Categories.Count(c =>
            c.Equals(RunRingTaskCategories.Flowers, StringComparison.OrdinalIgnoreCase));
        var bound = plan2.Categories.Count(c =>
            c.Equals(RunRingTaskCategories.BoundTianjing, StringComparison.OrdinalIgnoreCase));
        Assert.True(flowers + bound >= 1);
    }

    [Fact]
    public void Config_IsActive()
    {
        var cfg = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        cfg.LoadAsync().GetAwaiter().GetResult();
        Assert.True(cfg.IsRunRingTaskQuotasActive);
    }

    private static RunRingTaskQuotasConfigFile LoadQuotas()
    {
        var cfg = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        cfg.LoadAsync().GetAwaiter().GetResult();
        return cfg.RunRingTaskQuotas;
    }
}
