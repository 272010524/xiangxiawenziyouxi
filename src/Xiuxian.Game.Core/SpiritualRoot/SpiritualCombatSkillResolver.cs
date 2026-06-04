using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Constitution;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.SpiritualRoot;

public static class SpiritualCombatSkillResolver
{
    public static CombatSkillHit? TryResolve(PlayerEntity player, string cmd, GameConfigStore config)
    {
        if (!config.IsSpiritualRootGameplayActive || string.IsNullOrWhiteSpace(cmd))
            return null;

        var flags = PlayerFlagsHelper.Load(player);
        var st = SpiritualRootGameplayStateHelper.Load(flags);
        var activeId = SpiritualRootGameplayStateHelper.ActiveRootId(st);
        if (activeId is null) return null;

        var hideBase = st.MutatedRoot is not null && config.SpiritualRootsGameplay.Rules.HideBaseWhenVariant;
        cmd = cmd.Trim();

        foreach (var sk in config.SpiritualRootSkills.Skills)
        {
            if (!st.LearnedSkills.Contains(sk.SkillKey)) continue;
            if (hideBase && sk.RootId == st.BaseRoot) continue;
            if (sk.RootId != activeId && sk.RootId != st.MutatedRoot && sk.RootId != st.BaseRoot) continue;
            if (!sk.DisplayName.Equals(cmd, StringComparison.OrdinalIgnoreCase)
                && !sk.SkillKey.Equals(cmd, StringComparison.OrdinalIgnoreCase))
                continue;

            var lv = st.SkillLevels.GetValueOrDefault(sk.SkillKey, 1);
            var totalPct = SpiritualCombatMath.TotalSkillDamagePercent(
                config, sk.BaseDamagePercent, lv, st.RootAptitude);
            var cost = SpiritualCombatMath.ResolveSpiritCost(config, sk.CostKey);
            return new CombatSkillHit(sk.SkillKey, sk.DisplayName,
                SpiritualCombatMath.MultiplierFromPercent(totalPct), cost);
        }

        return TryResolveDivine(player, cmd, config, st);
    }

    private static CombatSkillHit? TryResolveDivine(
        PlayerEntity player,
        string cmd,
        GameConfigStore config,
        SpiritualRootGameplayState st)
    {
        var divine = config.SpiritualRootSkills.DivineSkills;
        if (divine is null) return null;

        var constState = ConstitutionStateHelper.Load(player);
        if (!constState.DomainEnabled) return null;

        var def = ConstitutionStateHelper.GetActiveDef(player, config);
        if (def is null) return null;

        if (divine.MidTier is { } mid
            && mid.Names.Any(n => n.Equals(cmd, StringComparison.OrdinalIgnoreCase))
            && constState.LearnedDivineSkills.Count > 0)
        {
            var totalPct = SpiritualCombatMath.TotalSkillDamagePercent(
                config, mid.BaseDamagePercent, skillLevel: 1, st.RootAptitude);
            var cost = SpiritualCombatMath.ResolveSpiritCost(config, mid.CostKey);
            return new CombatSkillHit($"divine_mid_{cmd}", cmd,
                SpiritualCombatMath.MultiplierFromPercent(totalPct), cost, RequiresDomain: true);
        }

        if (divine.HighTier is { } high)
        {
            var mapped = high.ByConstitution.GetValueOrDefault(def.Key ?? "");
            if (mapped is not null
                && mapped.Equals(cmd, StringComparison.OrdinalIgnoreCase)
                && constState.LearnedDivineSkills.Count > 0)
            {
                var totalPct = SpiritualCombatMath.TotalSkillDamagePercent(
                    config, high.BaseDamagePercent, skillLevel: 1, st.RootAptitude);
                var cost = SpiritualCombatMath.ResolveSpiritCost(config, high.CostKey);
                return new CombatSkillHit($"divine_high_{cmd}", cmd,
                    SpiritualCombatMath.MultiplierFromPercent(totalPct), cost, RequiresDomain: true);
            }
        }

        return null;
    }
}
