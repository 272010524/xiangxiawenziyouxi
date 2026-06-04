namespace Xiuxian.Game.Abstractions.Conquest;

public interface IConquestBeastParticipationService
{
    bool IsActive { get; }

    Task<(bool Ok, string Reply)> OpenMercenaryAsync(string wxId, string? chatId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> OpenConquestAsync(string wxId, string? chatId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> SweepMercenaryAsync(string wxId, int count, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> SweepConquestAsync(string wxId, int count, CancellationToken ct = default);

    Task<bool> IsInBattleAsync(string wxId, CancellationToken ct = default);
    Task<bool> HasActiveBattleInChatAsync(string? chatId, CancellationToken ct = default);
    bool LooksLikeCombatInput(string text);
    Task<(bool Handled, string? Reply)> TryHandleCombatInputAsync(string wxId, string? chatId, string input, CancellationToken ct = default);
}
