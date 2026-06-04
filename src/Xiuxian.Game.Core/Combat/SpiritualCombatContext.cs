namespace Xiuxian.Game.Core.Combat;

public sealed record SpiritualCombatContext(
    string? AttackerRootId,
    string? DefenderRootId,
    double DomainDamageMultiplier = 1.0);
