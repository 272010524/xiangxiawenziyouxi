using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.RunRing;

public static class RunRingTaskPlanner
{
    public sealed record PlanResult(List<string> Categories, int ForcedLowerRealmRingIndex);

    public static PlanResult Build(int playerLevel, int runIndex, RunRingTaskQuotasConfigFile quotas)
    {
        var rings = Math.Max(1, quotas.RingsPerPlan);
        var slots = Enumerable.Repeat("filler", rings).ToArray();
        var counts = quotas.Per100RingLimits.ToDictionary(
            kv => kv.Key,
            kv => 0,
            StringComparer.OrdinalIgnoreCase);

        void Place(string category, int n)
        {
            if (n <= 0) return;
            counts.TryGetValue(category, out var cur);
            counts[category] = cur + n;
            var placed = 0;
            var attempts = 0;
            while (placed < n && attempts < rings * 4)
            {
                attempts++;
                var idx = Random.Shared.Next(rings);
                if (!string.Equals(slots[idx], "filler", StringComparison.Ordinal))
                    continue;
                slots[idx] = category;
                placed++;
            }
        }

        foreach (var req in quotas.RequiredCategoriesPer100Rings)
            Place(req, 1);

        foreach (var (key, limit) in quotas.Per100RingLimits)
        {
            var need = Math.Max(0, limit.Min - counts.GetValueOrDefault(key));
            if (need > 0) Place(key, need);
        }

        var ftTier = quotas.FlowersAndBoundTianjingByPlayerLevel
            .FirstOrDefault(t => playerLevel >= t.MinLevel && playerLevel <= t.MaxLevel)
            ?? quotas.FlowersAndBoundTianjingByPlayerLevel.LastOrDefault();
        var bias = RunRingTaskQuotaService.QuotaBias(quotas, runIndex);
        if (ftTier is not null)
        {
            var minTotal = BiasedMin(runIndex, ftTier.TotalOccurrencesMin, ftTier.TotalOccurrencesMax, bias);
            var maxTotal = (int)Math.Min(ftTier.TotalOccurrencesMax,
                Math.Ceiling(ftTier.TotalOccurrencesMax * Math.Max(1.0, bias)));
            var total = Random.Shared.Next(minTotal, maxTotal + 1);
            var flowersTarget = quotas.Per100RingLimits.GetValueOrDefault(RunRingTaskCategories.Flowers);
            var flowersMax = flowersTarget?.Max ?? 5;
            var flowers = Math.Clamp(Random.Shared.Next(1, Math.Max(2, total)), 1, Math.Min(flowersMax, total));
            var bound = Math.Max(0, total - flowers);
            Place(RunRingTaskCategories.Flowers, Math.Max(0, flowers - counts.GetValueOrDefault(RunRingTaskCategories.Flowers)));
            Place(RunRingTaskCategories.BoundTianjing, Math.Max(0, bound - counts.GetValueOrDefault(RunRingTaskCategories.BoundTianjing)));
        }

        var equipMax = quotas.EquipmentTaskRules.MaxPer100Rings;
        var equipLimit = quotas.Per100RingLimits.GetValueOrDefault(RunRingTaskCategories.SubmitEquipmentByRealm);
        var equipNeed = Math.Max(equipLimit?.Min ?? 1, equipMax > 0 ? 1 : 0);
        equipNeed = Math.Min(equipMax, (int)Math.Ceiling(equipNeed * Math.Max(1.0, bias)));
        Place(RunRingTaskCategories.SubmitEquipmentByRealm,
            Math.Max(0, equipNeed - counts.GetValueOrDefault(RunRingTaskCategories.SubmitEquipmentByRealm)));

        var fillers = new[]
        {
            RunRingTaskCategories.LingcaoXuantie,
            RunRingTaskCategories.SpiritStonesSubmit,
            RunRingTaskCategories.PillsOrEquipment,
            RunRingTaskTypes.AfkLilian,
            RunRingTaskTypes.Free
        };
        for (var i = 0; i < rings; i++)
        {
            if (!string.Equals(slots[i], "filler", StringComparison.Ordinal)) continue;
            slots[i] = fillers[Random.Shared.Next(fillers.Length)];
        }

        var forcedRing = -1;
        if (quotas.EquipmentTaskRules.ForcedLowerRealmLevelsBelow > 0)
        {
            var equipRings = Enumerable.Range(0, rings)
                .Where(i => string.Equals(slots[i], RunRingTaskCategories.SubmitEquipmentByRealm, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (equipRings.Count > 0)
                forcedRing = equipRings[Random.Shared.Next(equipRings.Count)];
        }

        return new PlanResult(slots.ToList(), forcedRing);
    }

    private static int BiasedMin(int runIndex, int tierMin, int tierMax, double quotaBias = 1.0)
    {
        var span = Math.Max(0, tierMax - tierMin);
        var bump = runIndex * Math.Max(1, (span + 2) / 3);
        var baseMin = Math.Clamp(tierMin + bump, tierMin, tierMax);
        if (quotaBias <= 1.0) return baseMin;
        return Math.Clamp((int)Math.Ceiling(baseMin * quotaBias), tierMin, tierMax);
    }
}
