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
    public void Planner_Run2_HasMoreFlowersThanRun0_OnAverage()
    {
        var quotas = LoadQuotas();
        var sum0 = 0;
        var sum2 = 0;
        for (var i = 0; i < 20; i++)
        {
            sum0 += RunRingTaskPlanner.Build(120, 0, quotas).Categories.Count(c =>
                c.Equals(RunRingTaskCategories.Flowers, StringComparison.OrdinalIgnoreCase));
            sum2 += RunRingTaskPlanner.Build(120, 2, quotas).Categories.Count(c =>
                c.Equals(RunRingTaskCategories.Flowers, StringComparison.OrdinalIgnoreCase));
        }
        Assert.True(sum2 > sum0);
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
