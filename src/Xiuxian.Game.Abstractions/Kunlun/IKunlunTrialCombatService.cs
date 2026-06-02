namespace Xiuxian.Game.Abstractions.Kunlun;

public interface IKunlunTrialCombatService
{
    Task<bool> IsInTrialCombatAsync(string wxId, CancellationToken cancellationToken = default);
    Task<bool> IsTrialLockedAsync(string wxId, CancellationToken cancellationToken = default);
    bool IsAllowedCommandDuringCombat(string commandName);
    bool LooksLikeCombatInput(string inputText);
    Task<(bool Handled, string? Reply)> TryHandleCombatInputAsync(
        string wxId, string inputText, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> MoveTrialAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ReviveTrialAsync(string wxId, CancellationToken cancellationToken = default);
    void Tick(DateTimeOffset now);
}
