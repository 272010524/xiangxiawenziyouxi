namespace Xiuxian.Game.Abstractions.HeartMethods;

public interface IHeartMethodService
{
    Task<string> ShowHeartMethodsAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> UpgradeAsync(string wxId, string methodKey, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> BreakthroughAsync(string wxId, string methodKey, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ExchangeScrollsAsync(string wxId, int batches, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ConvertCultivationAsync(string wxId, long amount, CancellationToken cancellationToken = default);
}
