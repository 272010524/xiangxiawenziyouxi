namespace Xiuxian.Game.Abstractions.Tower;

public interface ITowerService
{
    Task<string> ShowTowerAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ChallengeAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> SweepAsync(string wxId, CancellationToken cancellationToken = default);
}
