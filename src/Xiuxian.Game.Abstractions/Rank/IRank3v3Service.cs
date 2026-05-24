namespace Xiuxian.Game.Abstractions.Rank;

public interface IRank3v3Service
{
    Task<string> ShowRankAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> MatchAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> LeaderboardAsync(CancellationToken cancellationToken = default);
}
