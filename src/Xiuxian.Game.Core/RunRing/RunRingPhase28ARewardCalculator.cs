using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.RunRing;

public static class RunRingPhase28ARewardCalculator
{
    public static bool UsesLevelCurve(RunRingConfigFile cfg) =>
        string.Equals(cfg.RewardCurveMode, "level_percent", StringComparison.OrdinalIgnoreCase);

    public static long TotalSpiritStonesForHundredRing(int playerLevel, RunRingConfigFile cfg)
    {
        var h = cfg.HundredRingLingshi;
        if (playerLevel >= 361) return h.Level361Plus;
        if (playerLevel <= 91) return h.Level91;
        var t = (playerLevel - 91) / (double)(360 - 91);
        return (long)Math.Round(h.Level91 + (h.Level360 - h.Level91) * Math.Clamp(t, 0, 1));
    }

    public static long TotalCultivationForHundredRing(int playerLevel, GameConfigStore config, RunRingConfigFile cfg)
    {
        if (playerLevel >= 361)
            return cfg.Level361PlusCultivationPerHundred;
        var pct = ResolveExpPercent(playerLevel, cfg);
        var expToNext = config.GetExpToNext(playerLevel);
        return (long)(expToNext * (pct / 100.0));
    }

    public static int ResolveExpPercent(int playerLevel, RunRingConfigFile cfg)
    {
        foreach (var tier in cfg.HundredRingExpPercentTiers.OrderBy(t => t.MinLevel))
        {
            if (playerLevel >= tier.MinLevel && playerLevel <= tier.MaxLevel)
                return tier.PercentOfLevelExp;
        }
        return 100;
    }

    public static (long Cult, long Stone) ForRing(
        int ring,
        int playerLevel,
        double runDecay,
        GameConfigStore config,
        RunRingConfigFile cfg)
    {
        if (!UsesLevelCurve(cfg))
            return LegacySample(ring, runDecay, cfg);

        var rings = Math.Max(1, cfg.RingsPerRun);
        var cultTotal = TotalCultivationForHundredRing(playerLevel, config, cfg);
        var stoneTotal = TotalSpiritStonesForHundredRing(playerLevel, cfg);
        var cultAlloc = DistributeAcrossRings(cultTotal, rings);
        var stoneAlloc = DistributeAcrossRings(stoneTotal, rings);
        var idx = Math.Clamp(ring, 1, rings) - 1;
        return ((long)(cultAlloc[idx] * runDecay), (long)(stoneAlloc[idx] * runDecay));
    }

    private static (long Cult, long Stone) LegacySample(int ring, double decay, RunRingConfigFile cfg)
    {
        var samples = cfg.RingRewardSamples.OrderBy(s => s.Ring).ToList();
        if (samples.Count == 0)
            return ((long)(2000 * ring * decay), (long)(1000 * ring * decay));
        if (ring <= samples[0].Ring)
            return Scale(samples[0], decay);
        if (ring >= samples[^1].Ring)
            return Scale(samples[^1], decay);
        for (var i = 0; i < samples.Count - 1; i++)
        {
            var a = samples[i];
            var b = samples[i + 1];
            if (ring >= a.Ring && ring <= b.Ring)
            {
                var t = (ring - a.Ring) / (double)(b.Ring - a.Ring);
                var cult = (long)((a.Cultivation + (b.Cultivation - a.Cultivation) * t) * decay);
                var stone = (long)((a.SpiritStones + (b.SpiritStones - a.SpiritStones) * t) * decay);
                return (cult, stone);
            }
        }
        return Scale(samples[^1], decay);
    }

    private static (long, long) Scale(RunRingRewardSample s, double decay) =>
        ((long)(s.Cultivation * decay), (long)(s.SpiritStones * decay));

    /// <summary>Ring weights 1..N; sum equals <paramref name="total"/>.</summary>
    public static long[] DistributeAcrossRings(long total, int rings)
    {
        if (rings <= 0) return [];
        if (total <= 0) return new long[rings];
        var weights = Enumerable.Range(1, rings).Select(i => (long)i).ToArray();
        var weightSum = weights.Sum();
        var raw = weights.Select(w => (double)total * w / weightSum).ToArray();
        var alloc = raw.Select(Math.Floor).Select(x => (long)x).ToArray();
        var remainder = total - alloc.Sum();
        var order = raw.Select((v, i) => (Frac: v - Math.Floor(v), i))
            .OrderByDescending(x => x.Frac)
            .Select(x => x.i)
            .ToList();
        for (var r = 0; r < remainder && r < order.Count; r++)
            alloc[order[r]]++;
        return alloc;
    }
}
