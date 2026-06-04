using System.Text.Json;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Constitution;
using Xiuxian.Game.Core.Equipment;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Domain;

public sealed record DomainCombatState(
    string? DomainKey,
    string DisplayName,
    int CombatLevel,
    bool Expanded,
    DomainEffectDef? Effect,
    DomainActiveEffectDef? ActiveTier);

internal static class DomainCombatResolver
{
    public static bool IsEffectsActive(GameConfigStore config) =>
        string.Equals(config.DomainEffects.Status, "active", StringComparison.OrdinalIgnoreCase)
        && config.DomainEffects.Effects.Count > 0;

    public static DomainCombatState Resolve(PlayerEntity p, GameConfigStore config)
    {
        var state = ConstitutionStateHelper.Load(p);
        var key = state.DomainKey;
        var name = ResolveDisplayName(key, config);
        if (!IsEffectsActive(config) || string.IsNullOrEmpty(key) || !state.DomainEnabled || state.DomainLevel < 1)
            return new DomainCombatState(key, name, state.DomainLevel, false, null, null);

        var effect = config.DomainEffects.Effects.FirstOrDefault(e =>
            string.Equals(e.DomainKey, key, StringComparison.OrdinalIgnoreCase));
        var active = state.DomainLevel >= 2 ? effect?.ActiveL2 : effect?.ActiveL1;
        return new DomainCombatState(key, name, state.DomainLevel, true, effect, active);
    }

    public static string ResolveDisplayName(string? domainKey, GameConfigStore config)
    {
        if (string.IsNullOrEmpty(domainKey)) return "";
        return config.DomainDefinitions.Domains
            .FirstOrDefault(d => string.Equals(d.Key, domainKey, StringComparison.OrdinalIgnoreCase))
            ?.Name ?? domainKey;
    }

    public static double DamageOutMultiplier(DomainCombatState domain)
    {
        if (!domain.Expanded || domain.ActiveTier is null) return 1.0;
        var pct = domain.ActiveTier.SkillDamagePercent
                  + domain.ActiveTier.AttackPercent;
        return 1.0 + pct / 100.0;
    }

    public static double DamageInReduction(DomainCombatState domain)
    {
        if (!domain.Expanded || domain.ActiveTier is null) return 0;
        return domain.ActiveTier.DamageReductionPercent / 100.0;
    }

    public static bool ShouldNullifyIncomingAttack(DomainCombatState attackerDomain, bool hasTeammates)
    {
        if (!attackerDomain.Expanded || attackerDomain.ActiveTier is null) return false;
        if (!attackerDomain.ActiveTier.ElseNullifyAttack) return false;
        var pct = attackerDomain.ActiveTier.IllusionAttackAllyPercent;
        if (hasTeammates && pct > 0)
            return Random.Shared.Next(100) < pct;
        return !hasTeammates;
    }

    public static bool ShouldNullifyBossCounter(DomainCombatState domain) =>
        domain.Expanded
        && string.Equals(domain.DomainKey, "jinghua_shuiyue", StringComparison.OrdinalIgnoreCase)
        && domain.ActiveTier?.ElseNullifyAttack == true;

    public static long ApplyOutgoingDamage(long baseDamage, DomainCombatState domain) =>
        (long)(baseDamage * DamageOutMultiplier(domain));

    public static long ApplyIncomingDamage(long baseDamage, DomainCombatState domain)
    {
        var red = DamageInReduction(domain);
        return red > 0 ? (long)(baseDamage * (1.0 - red)) : baseDamage;
    }

    public static long? DrainOnHit(DomainCombatState domain, long enemyCurrentHp)
    {
        if (!domain.Expanded || domain.ActiveTier is null) return null;
        var pct = domain.ActiveTier.DrainEnemyCurrentHpPerTurnPercent;
        if (pct <= 0) return null;
        return Math.Max(1, enemyCurrentHp * pct / 100);
    }

    public static void OnPlayerAttack(DungeonCombatant me, DomainCombatState domain)
    {
        if (!domain.Expanded || domain.ActiveTier is null) return;
        var grow = domain.ActiveTier.OnAttackStatGrowthPercent;
        if (grow <= 0) return;
        me.DomainAttackStacks += grow;
    }

    public static double LiudaoGrowthMultiplier(DungeonCombatant me) =>
        1.0 + me.DomainAttackStacks / 100.0;

    public static void TickCurseMark(CombatSession session, string domainKey)
    {
        if (!string.Equals(domainKey, "zhouzhu_huixiang", StringComparison.OrdinalIgnoreCase)) return;
        foreach (var c in session.Team.Values.Where(x => !x.Dead && x.Hp > 0))
            c.CurseMarkStacks++;
    }

    public static long CurseMarkDamageBonus(DungeonCombatant target) =>
        target.CurseMarkStacks > 0 ? target.CurseMarkStacks * 50L : 0;

    /// <summary>领域展开时压制套装战斗触发效果（属性加成仍由 AttributeCalculator 结算）。</summary>
    public static bool SuppressEquipmentSetCombatEffects(PlayerEntity p, GameConfigStore config)
    {
        if (!config.DomainEffects.PriorityOverEquipmentSet) return false;
        var d = Resolve(p, config);
        return d.Expanded && d.Effect is not null;
    }

    public static bool EquipmentSetCombatPassiveAllowed(PlayerEntity p, GameConfigStore config)
    {
        if (!ArtifactSetBonusCalculator.IsActive(config)) return true;
        return !SuppressEquipmentSetCombatEffects(p, config);
    }
}
