namespace Xiuxian.Game.Abstractions.Arena;

public interface IArenaService
{
    Task<string> ShowArenaHelpAsync(CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> EnterArenaAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> LeaveArenaAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ChallengePlayerAsync(string wxId, long targetPlayerId, CancellationToken cancellationToken = default);
    Task<string> ListArenaPlayersAsync(CancellationToken cancellationToken = default);
}
