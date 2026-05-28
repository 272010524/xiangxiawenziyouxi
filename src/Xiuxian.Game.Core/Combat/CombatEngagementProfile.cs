namespace Xiuxian.Game.Core.Combat;

/// <summary>即时战单回合数值模板（按玩法模式区分）。</summary>
public sealed record CombatEngagementProfile(
    double CritRate,
    int BasicDamageMin,
    int BasicDamageMax,
    int SkillDamageMin,
    int SkillDamageMax,
    int CounterDamageMin,
    int CounterDamageMax,
    int SkillMpCost,
    int CommandCooldownSeconds,
    int AttackCooldownSeconds,
    int SkillCooldownSeconds)
{
    public static CombatEngagementProfile For(CombatMode mode) => mode switch
    {
        CombatMode.RunRingTaofa => new(0.18, 100, 400, 150, 450, 20, 100, 60, 5, 12, 6),
        CombatMode.Boss => new(0.15, 80, 220, 100, 300, 30, 120, 80, 5, 2, 6),
        CombatMode.Dungeon => new(0.15, 80, 220, 100, 300, 30, 120, 80, 5, 2, 6),
        CombatMode.Arena => new(0.15, 80, 220, 100, 300, 30, 120, 80, 5, 2, 6),
        CombatMode.Duel => new(0.15, 80, 220, 100, 300, 30, 120, 80, 5, 2, 6),
        _ => new(0.15, 80, 220, 100, 300, 30, 120, 80, 5, 2, 6)
    };
}
