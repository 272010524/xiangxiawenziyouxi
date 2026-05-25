namespace Xiuxian.Game.Abstractions.Guild;

public interface IHeavenlyCourtCombatService
{
    Task<bool> IsInCombatAsync(string wxId, CancellationToken ct = default);
    Task<(bool Handled, string? Reply)> TryHandleCombatInputAsync(string wxId, string input, CancellationToken ct = default);
}
