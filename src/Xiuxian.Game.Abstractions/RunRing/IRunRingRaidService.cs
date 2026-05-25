namespace Xiuxian.Game.Abstractions.RunRing;

public interface IRunRingRaidService
{
    Task<bool> IsInRaidCombatAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> StartRaidAsync(string wxId, CancellationToken ct = default);
    Task<(bool Handled, string? Reply)> TryHandleCombatInputAsync(string wxId, string input, CancellationToken ct = default);
}
