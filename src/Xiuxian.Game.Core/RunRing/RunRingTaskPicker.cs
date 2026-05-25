using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.RunRing;

public static class RunRingTaskPicker
{
    public static RunRingTaskDef Pick(IReadOnlyList<RunRingTaskDef> pool, int playerLevel, RunRingConfigFile config)
    {
        if (pool.Count == 0)
            throw new InvalidOperationException("跑环任务池为空");
        if (pool.Count == 1) return pool[0];

        var tier = config.LevelWeightTiers
            .Where(t => playerLevel >= t.MinPlayerLevel)
            .OrderByDescending(t => t.MinPlayerLevel)
            .FirstOrDefault();

        if (tier?.TypeWeights is null || tier.TypeWeights.Count == 0)
            return pool[Random.Shared.Next(pool.Count)];

        var weighted = new List<RunRingTaskDef>();
        foreach (var task in pool)
        {
            var w = tier.TypeWeights.GetValueOrDefault(task.Type, 1);
            if (w <= 0) continue;
            for (var i = 0; i < w; i++)
                weighted.Add(task);
        }

        if (weighted.Count == 0)
            return pool[Random.Shared.Next(pool.Count)];
        return weighted[Random.Shared.Next(weighted.Count)];
    }
}
