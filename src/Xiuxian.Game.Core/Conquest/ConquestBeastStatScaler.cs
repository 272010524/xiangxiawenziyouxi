using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.Conquest;

public static class ConquestBeastStatScaler
{
    public static (long Hp, long Attack, long Defense) Scale(int playerLevel, ConquestBeastParticipationScalingDef scaling)
    {
        var cap = Math.Max(2, scaling.CapLevel);
        return (
            ScaleLinear(playerLevel, scaling.HpAtLevel1, scaling.HpAtCap, cap),
            ScaleLinear(playerLevel, scaling.AttackAtLevel1, scaling.AttackAtCap, cap),
            ScaleLinear(playerLevel, scaling.DefenseAtLevel1, scaling.DefenseAtCap, cap));
    }

    public static long ScaleLinear(int level, long at1, long atCap, int capLevel)
    {
        level = Math.Max(1, level);
        if (level >= capLevel) return atCap;
        var t = (level - 1) / (double)(capLevel - 1);
        return Math.Max(1, (long)(at1 + t * (atCap - at1)));
    }
}
