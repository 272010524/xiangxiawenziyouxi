namespace Xiuxian.Game.Core.Combat;

public sealed record CombatTurnResult(long DamageDealt, long DamageTaken, bool IsCrit);

public static class CombatTurnResolver
{
    public static CombatTurnResult Resolve(
        long attackerAtk,
        long enemyAtk,
        CombatSkillHit? skill,
        CombatEngagementProfile profile)
    {
        var isCrit = Random.Shared.NextDouble() < profile.CritRate;
        var dmg = skill is null
            ? Math.Max(1, attackerAtk / 2 + Random.Shared.Next(profile.BasicDamageMin, profile.BasicDamageMax + 1))
            : Math.Max(1, (long)(attackerAtk * skill.Multiplier) + Random.Shared.Next(profile.SkillDamageMin, profile.SkillDamageMax + 1));
        if (isCrit) dmg = (long)(dmg * 1.5);
        var taken = Math.Max(1, enemyAtk / 2 + Random.Shared.Next(profile.CounterDamageMin, profile.CounterDamageMax + 1));
        return new CombatTurnResult(dmg, taken, isCrit);
    }
}
