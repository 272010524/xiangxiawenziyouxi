namespace Xiuxian.Game.Abstractions.Social;

public interface ICharmService
{
    Task<string> ShowMyCharmAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ShowLeaderboardAsync(CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> GiveFlowersAsync(string wxId, long targetUid, int count, CancellationToken cancellationToken = default);
    Task<int> GetCultivationBonusPercentAsync(string wxId, CancellationToken cancellationToken = default);
    Task ProcessWeeklyTickAsync(CancellationToken cancellationToken = default);
}
