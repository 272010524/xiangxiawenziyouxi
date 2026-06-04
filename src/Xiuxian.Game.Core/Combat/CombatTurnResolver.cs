using Xiuxian.Game.Content;
using Xiuxian.Game.Core.SpiritualRoot;

namespace Xiuxian.Game.Core.Combat;

public sealed record CombatTurnResult(long DamageDealt, long DamageTaken, bool IsCrit);

public static class CombatTurnResolver
{
    public static CombatTurnResult Resolve(
        long attackerAtk,
        long enemyAtk,
        CombatSkillHit? skill,
        CombatEngagementProfile profile,
        GameConfigStore? config = null,
        SpiritualCombatContext? spiritual = null)
    {
        var useSpiritual = config?.IsSpiritualRootGameplayActive == true && spiritual is not null;
        var effectiveAtk = useSpiritual
            ? (long)(attackerAtk * Math.Max(0.01, spiritual!.DomainDamageMultiplier))
            : attackerAtk;

        var isCrit = Random.Shared.NextDouble() < profile.CritRate;
        var isSkill = skill is not null;
        long dmg;
        if (useSpiritual)
        {
            dmg = isSkill
                ? Math.Max(1, (long)(effectiveAtk * skill!.Multiplier)
                               + Random.Shared.Next(profile.SkillDamageMin, profile.SkillDamageMax + 1))
                : Math.Max(1, effectiveAtk
                               + Random.Shared.Next(profile.BasicDamageMin, profile.BasicDamageMax + 1));
        }
        else
        {
            dmg = isSkill
                ? Math.Max(1, (long)(effectiveAtk * skill!.Multiplier)
                               + Random.Shared.Next(profile.SkillDamageMin, profile.SkillDamageMax + 1))
                : Math.Max(1, effectiveAtk / 2
                               + Random.Shared.Next(profile.BasicDamageMin, profile.BasicDamageMax + 1));
        }

        if (isCrit) dmg = (long)(dmg * 1.5);
        if (useSpiritual && config is not null)
        {
            dmg = SpiritualCombatMath.ApplyRestraintLayers(
                dmg, config, spiritual!.AttackerRootId, spiritual.DefenderRootId, isSkill);
        }

        var taken = Math.Max(1, enemyAtk / 2 + Random.Shared.Next(profile.CounterDamageMin, profile.CounterDamageMax + 1));
        return new CombatTurnResult(dmg, taken, isCrit);
    }
}
