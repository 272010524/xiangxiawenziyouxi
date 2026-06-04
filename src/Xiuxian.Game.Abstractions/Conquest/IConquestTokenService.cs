namespace Xiuxian.Game.Abstractions.Conquest;

public interface IConquestTokenService
{
    bool IsActive { get; }

    Task<string> ShowHomeAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ShowMercenaryAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ShowRecordsAsync(string wxId, CancellationToken cancellationToken = default);

    Task<(bool Ok, string Reply)> BuyTokensAsync(string wxId, int count, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> OpenAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> OpenInChatAsync(string wxId, string? chatId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> SweepAsync(string wxId, int count, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> HireAsync(string wxId, int count, string? targetWxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> UseMercenaryAsync(string wxId, CancellationToken cancellationToken = default);
}
