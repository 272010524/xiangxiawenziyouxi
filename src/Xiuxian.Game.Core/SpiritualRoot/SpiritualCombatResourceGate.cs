using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;

namespace Xiuxian.Game.Core.SpiritualRoot;

public static class SpiritualCombatResourceGate
{
    public static (bool Ok, string? Error) ValidateSkillCast(
        CombatSkillHit? skill,
        int currentSpirit,
        bool domainActive,
        GameConfigStore config)
    {
        if (skill is null || !config.IsSpiritualRootGameplayActive)
            return (true, null);

        if (skill.RequiresDomain && !domainActive)
            return (false, "❌魂级神技需在领域内释放");

        if (skill.SpiritCost > 0 && currentSpirit < skill.SpiritCost)
        {
            var tpl = config.SpiritualSkillCosts.DomainSoulRules?.InsufficientSpiritPower?.MessageTemplate;
            if (!string.IsNullOrWhiteSpace(tpl))
                return (false, tpl
                    .Replace("{skillName}", skill.Name, StringComparison.Ordinal)
                    .Replace("{required}", skill.SpiritCost.ToString(), StringComparison.Ordinal)
                    .Replace("{remaining}", currentSpirit.ToString(), StringComparison.Ordinal));
            return (false, $"❌灵力不足!使用{skill.Name}需要{skill.SpiritCost}当前剩余:{currentSpirit}🧿");
        }

        return (true, null);
    }

    public static string? TryConsumeDomainSoul(
        ref int soul,
        ref bool domainActive,
        int domainLevel,
        GameConfigStore config)
    {
        if (!domainActive || !config.IsSpiritualRootGameplayActive) return null;
        var upkeep = SpiritualCombatMath.DomainSoulUpkeepPerRound(config, domainLevel);
        if (upkeep <= 0) return null;
        if (soul < upkeep)
        {
            domainActive = false;
            var tpl = config.SpiritualSkillCosts.DomainSoulRules?.InsufficientSoulPower?.MessageTemplate;
            return string.IsNullOrWhiteSpace(tpl)
                ? $"❌魂力不足!领域已关闭，当前剩余:{soul}🔮"
                : tpl.Replace("{remaining}", soul.ToString(), StringComparison.Ordinal);
        }

        soul = Math.Max(0, soul - upkeep);
        return null;
    }

    public static void ConsumeSpirit(ref int spirit, CombatSkillHit? skill)
    {
        if (skill?.SpiritCost > 0)
            spirit = Math.Max(0, spirit - skill.SpiritCost);
    }

    public static void ConsumeSpirit(ref long spirit, CombatSkillHit? skill)
    {
        if (skill?.SpiritCost > 0)
            spirit = Math.Max(0, spirit - skill.SpiritCost);
    }
}
