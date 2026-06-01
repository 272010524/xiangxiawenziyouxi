using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.Players;

public static class RealmBonusCalculator
{
    public static double GetTotalBonusPercent(GameConfigStore config, int level)
    {
        if (!config.IsRealmAscensionActive || level < 281)
            return 0;

        var milestones = config.RealmAscension.BonusMilestones
            .OrderBy(m => m.Level)
            .ToList();
        if (milestones.Count == 0)
            return ComputeFallbackPercent(level);

        RealmBonusMilestone? prev = null;
        foreach (var m in milestones)
        {
            if (level < m.Level)
            {
                if (prev is null) return 0;
                if (prev.Level == m.Level) return m.TotalBonusPercent;
                var t = (double)(level - prev.Level) / (m.Level - prev.Level);
                return prev.TotalBonusPercent + t * (m.TotalBonusPercent - prev.TotalBonusPercent);
            }
            prev = m;
        }

        return milestones[^1].TotalBonusPercent;
    }

    private static double ComputeFallbackPercent(int level) => level switch
    {
        < 281 => 0,
        <= 290 => (level - 280) * 0.1,
        <= 300 => 1.0 + (level - 290) * 0.2,
        <= 310 => 3.0 + (level - 300) * 0.3,
        <= 320 => 6.0 + (level - 310) * 0.4,
        <= 330 => 10.0 + (level - 320) * 0.5,
        <= 340 => 15.0 + (level - 330) * 1.0,
        <= 350 => 25.0 + (level - 340) * 2.0,
        <= 360 => 45.0 + (level - 350) * 3.0,
        _ => 75.0
    };
}
