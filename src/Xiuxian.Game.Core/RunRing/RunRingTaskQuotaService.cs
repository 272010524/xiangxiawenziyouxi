using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.RunRing;

/// <summary>28B 二期：百环任务配额规划入口。</summary>
public static class RunRingTaskQuotaService
{
    public static RunRingTaskPlanner.PlanResult BuildPlan(int playerLevel, int runIndex, RunRingTaskQuotasConfigFile quotas) =>
        RunRingTaskPlanner.Build(playerLevel, runIndex, quotas);

    public static RunRingRoundDifficultyDef? GetRoundDifficulty(RunRingTaskQuotasConfigFile quotas, int runIndexZeroBased)
    {
        var oneBased = runIndexZeroBased + 1;
        return quotas.RoundDifficulty.FirstOrDefault(r => r.RunIndex == oneBased)
               ?? quotas.RoundDifficulty.FirstOrDefault(r => r.RunIndex == runIndexZeroBased);
    }

    public static int ScaleMaterialCount(int count, int runIndex, RunRingTaskQuotasConfigFile quotas)
    {
        if (runIndex <= 0) return count;
        var mode = GetRoundDifficulty(quotas, runIndex)?.MaterialMode ?? "highRange";
        return mode switch
        {
            "max" => count,
            "highRange" => Math.Max(1, (int)Math.Round(count * (0.7 + Random.Shared.NextDouble() * 0.3))),
            _ => Math.Max(1, (int)Math.Round(count * (0.7 + Random.Shared.NextDouble() * 0.3)))
        };
    }

    public static double QuotaBias(RunRingTaskQuotasConfigFile quotas, int runIndex) =>
        GetRoundDifficulty(quotas, runIndex)?.QuotaBias ?? 1.0;
}
