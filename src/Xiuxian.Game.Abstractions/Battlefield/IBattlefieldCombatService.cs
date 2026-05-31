namespace Xiuxian.Game.Abstractions.Battlefield;

public interface IBattlefieldCombatService
{
    Task<bool> IsInBattlefieldCombatAsync(string wxId, CancellationToken cancellationToken = default);
    Task<bool> IsCombatLockedAsync(string wxId, CancellationToken cancellationToken = default);
    bool IsAllowedCommandDuringCombat(string commandName);
    bool LooksLikeBattlefieldCombatInput(string inputText);
    Task<(bool Handled, string? Reply)> TryHandleCombatInputAsync(
        string wxId, string inputText, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> MoveBattlefieldAsync(
        string wxId, string? sourceChatId = null, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ReviveAsync(string wxId, CancellationToken cancellationToken = default);
    (bool Blocked, string Message) TryBlockNonBattlefieldActivity(string wxId);
}
