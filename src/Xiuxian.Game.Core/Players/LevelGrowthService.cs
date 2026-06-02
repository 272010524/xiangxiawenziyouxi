using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Players;

public sealed record LevelGrowthGrant(
    int Hp,
    int Attack,
    int Defense,
    int Crit,
    int Dodge,
    int Hit,
    int Resilience,
    int Potential);

public static class LevelGrowthService
{
    public static void EnsureBaseline(PlayerFlagsState flags, int currentLevel)
    {
        if (flags.LevelGrowthAppliedUpTo > 0) return;
        flags.LevelGrowthAppliedUpTo = Math.Max(1, currentLevel);
    }

    public static LevelGrowthGrant ApplyForLevel(GameConfigStore config, PlayerEntity p, PlayerFlagsState flags, int level)
    {
        EnsureBaseline(flags, p.Level);
        if (level <= flags.LevelGrowthAppliedUpTo)
            return new LevelGrowthGrant(0, 0, 0, 0, 0, 0, 0, 0);

        var band = ResolveBand(config, level);
        if (band is null) return new LevelGrowthGrant(0, 0, 0, 0, 0, 0, 0, 0);

        flags.LevelGrowthBonuses ??= new LevelGrowthBonusState();
        flags.LevelGrowthBonuses.Hp += band.Hp;
        flags.LevelGrowthBonuses.Attack += band.Attack;
        flags.LevelGrowthBonuses.Defense += band.Defense;
        flags.LevelGrowthBonuses.Crit += band.Crit;
        flags.LevelGrowthBonuses.Dodge += band.Dodge;
        flags.LevelGrowthBonuses.Hit += band.Hit;
        flags.LevelGrowthBonuses.Resilience += band.Resilience;

        p.UnallocatedPotential += band.Potential;
        flags.LevelGrowthAppliedUpTo = level;

        return new LevelGrowthGrant(
            band.Hp, band.Attack, band.Defense,
            band.Crit, band.Dodge, band.Hit, band.Resilience, band.Potential);
    }

    public static LevelGrowthGrant ApplyRange(
        GameConfigStore config, PlayerEntity p, PlayerFlagsState flags, int fromExclusive, int toInclusive)
    {
        var total = new LevelGrowthGrant(0, 0, 0, 0, 0, 0, 0, 0);
        for (var lv = fromExclusive + 1; lv <= toInclusive; lv++)
        {
            var g = ApplyForLevel(config, p, flags, lv);
            total = Sum(total, g);
        }
        return total;
    }

    public static string FormatGrantMessage(LevelGrowthGrant g) =>
        $"""
        🩸生命+{g.Hp}
        🗡攻击+{g.Attack}
        🛡防御+{g.Defense}
        💢暴击+{g.Crit}
        💨闪避+{g.Dodge}
        🎯命中+{g.Hit}
        🏋‍♀韧性+{g.Resilience}
        🪫潜能+{g.Potential}
        """;

    private static LevelGrowthBandDef? ResolveBand(GameConfigStore config, int level)
    {
        if (!string.Equals(config.LevelGrowthRules.Status, "active", StringComparison.OrdinalIgnoreCase))
            return null;
        return config.LevelGrowthRules.Bands
            .FirstOrDefault(b => level >= b.MinLevel && level <= b.MaxLevel);
    }

    private static LevelGrowthGrant Sum(LevelGrowthGrant a, LevelGrowthGrant b) =>
        new(
            a.Hp + b.Hp, a.Attack + b.Attack, a.Defense + b.Defense,
            a.Crit + b.Crit, a.Dodge + b.Dodge, a.Hit + b.Hit,
            a.Resilience + b.Resilience, a.Potential + b.Potential);
}
