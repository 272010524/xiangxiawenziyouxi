namespace Xiuxian.Game.Abstractions.Pvp;

public interface IDuelService
{
    Task<(bool Ok, string Reply)> ChallengeAsync(string wxId, long targetUid, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> AcceptAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> AttackAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ForfeitAsync(string wxId, CancellationToken cancellationToken = default);
}
