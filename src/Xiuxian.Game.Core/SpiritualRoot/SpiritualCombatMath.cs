using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.SpiritualRoot;

/// <summary>灵根战斗伤害与克制（27B）：技能倍率、克制层、领域乘区。</summary>
public static class SpiritualCombatMath
{
    public static int ProficiencyBonusPercent(GameConfigStore config, int level)
    {
        var prof = config.SpiritualSkillProgression.Proficiency;
        if (prof.MaxLevel <= 0) return 0;
        var clamped = Math.Clamp(level, 0, prof.MaxLevel);
        return clamped * prof.MaxBonusPercent / prof.MaxLevel;
    }

    public static int AptitudeBonusPercent(GameConfigStore config, int aptitude)
    {
        var apt = config.SpiritualSkillProgression.Aptitude;
        var clamped = Math.Clamp(aptitude, 0, apt.MaxPoints);
        return clamped / 10 * apt.BonusPer10PointsPercent;
    }

    public static int TotalSkillDamagePercent(GameConfigStore config, int basePercent, int skillLevel, int rootAptitude) =>
        basePercent + ProficiencyBonusPercent(config, skillLevel) + AptitudeBonusPercent(config, rootAptitude);

    public static double MultiplierFromPercent(int totalPercent) => Math.Max(0.01, totalPercent / 100.0);

    public static int ResolveSpiritCost(GameConfigStore config, string costKey)
    {
        var c = config.SpiritualSkillCosts.SpiritPowerCost;
        return costKey switch
        {
            SpiritualCombatCostKeys.ElementBaseSkill => c.ElementBaseSkill,
            SpiritualCombatCostKeys.VariantPrimarySkill => c.VariantPrimarySkill,
            SpiritualCombatCostKeys.DivineLowTier => c.DivineLowTier,
            SpiritualCombatCostKeys.DivineMidTier => c.DivineMidTier,
            SpiritualCombatCostKeys.DivineHighTier => c.DivineHighTier,
            _ => 0
        };
    }

    public static bool IsAttackerRestrained(
        GameConfigStore config,
        string? attackerRootId,
        string? defenderRootId,
        bool isSkill,
        bool fiveElementLayer)
    {
        if (!config.IsSpiritualRootGameplayActive
            || string.IsNullOrWhiteSpace(attackerRootId)
            || string.IsNullOrWhiteSpace(defenderRootId))
            return false;

        var layer = fiveElementLayer
            ? config.SpiritualRootRestraints.FiveElement
            : config.SpiritualRootRestraints.Variant;
        if (fiveElementLayer && !IsBaseElementRoot(attackerRootId)) return false;
        if (!fiveElementLayer && !IsVariantRoot(attackerRootId)) return false;
        if (isSkill && !layer.AppliesToSkills) return false;
        if (!isSkill && !layer.AppliesToNormalAttack) return false;
        return layer.Chain.Any(c =>
            string.Equals(c.Attacker, attackerRootId, StringComparison.OrdinalIgnoreCase)
            && string.Equals(c.Defender, defenderRootId, StringComparison.OrdinalIgnoreCase));
    }

    public static long ApplyRestraintLayers(
        long damage,
        GameConfigStore config,
        string? attackerRootId,
        string? defenderRootId,
        bool isSkill)
    {
        if (damage <= 0 || !config.IsSpiritualRootGameplayActive) return damage;
        var fe = config.SpiritualRootRestraints.FiveElement;
        if (IsAttackerRestrained(config, attackerRootId, defenderRootId, isSkill, fiveElementLayer: true))
            damage = ScaleByPercent(damage, fe.Percent);
        var va = config.SpiritualRootRestraints.Variant;
        if (IsAttackerRestrained(config, attackerRootId, defenderRootId, isSkill, fiveElementLayer: false))
            damage = ScaleByPercent(damage, va.Percent);
        return Math.Max(1, damage);
    }

    public static int DomainSoulUpkeepPerRound(GameConfigStore config, int domainLevel)
    {
        if (config.IsDomainGameplayActive)
        {
            var gate = domainLevel >= 2
                ? config.DomainHeartMethodRequirements.Activation.DomainLevel2
                : config.DomainHeartMethodRequirements.Activation.DomainLevel1;
            return gate.SoulPerTurn;
        }
        var rules = config.SpiritualSkillCosts.DomainSoulRules?.SoulPerTurnWhenExpanded;
        if (rules is null || rules.Count == 0) return 0;
        var key = domainLevel >= 2 ? "domainLevel2" : "domainLevel1";
        return rules.GetValueOrDefault(key, rules.Values.First());
    }

    private static long ScaleByPercent(long damage, int percent) =>
        (long)(damage * (1.0 + percent / 100.0));

    private static bool IsBaseElementRoot(string rootId) =>
        rootId is "metal" or "wood" or "water" or "fire" or "earth";

    private static bool IsVariantRoot(string rootId) =>
        rootId is "thunder" or "dark" or "yang" or "ice" or "wind";
}
