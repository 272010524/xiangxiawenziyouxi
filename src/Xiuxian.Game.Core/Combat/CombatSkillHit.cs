namespace Xiuxian.Game.Core.Combat;

public sealed record CombatSkillHit(
    string Key,
    string Name,
    double Multiplier,
    int SpiritCost = 0,
    bool RequiresDomain = false);
