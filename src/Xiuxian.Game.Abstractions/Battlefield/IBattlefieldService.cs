namespace Xiuxian.Game.Abstractions.Battlefield;

public interface IBattlefieldService
{
    Task<string> ShowBattlefieldAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ShowRulesAsync(CancellationToken cancellationToken = default);
    Task<string> ShowCommandsAsync(CancellationToken cancellationToken = default);
    Task<string> ShowRecordsAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ClaimWeeklyRewardAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ClaimSeasonRewardAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ClaimCompensationAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ShowMeritShopAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ExchangeMeritAsync(string wxId, int entryId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ClearAfkPenaltyAsync(string wxId, CancellationToken cancellationToken = default);
}
