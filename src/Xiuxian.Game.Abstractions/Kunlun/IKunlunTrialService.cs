namespace Xiuxian.Game.Abstractions.Kunlun;

public interface IKunlunTrialService
{
    Task<string> ShowHomeAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ShowRulesAsync(CancellationToken cancellationToken = default);
    Task<string> ShowRecordsAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ShowRankAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ShowMeritAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> StartMatchAsync(string wxId, string? mode, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> CancelMatchAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> EnterTrialAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> StartInstantTrialAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ClearTrialAfkBanAsync(string wxId, CancellationToken cancellationToken = default);
    void TickMatchmaking(DateTimeOffset now);
}
