using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.RunRing;

public static class RunRingHongmengXianqiExpHelper
{
    public static double ResolvePercent(int level, RunRingHongmengXianqiConfig cfg)
    {
        foreach (var tier in cfg.ExpPercentByLevel.OrderBy(t => t.MinLevel))
        {
            if (level >= tier.MinLevel && level <= tier.MaxLevel)
                return tier.Percent;
        }
        return cfg.ExpPercentByLevel.LastOrDefault()?.Percent ?? 0.3333;
    }
}
