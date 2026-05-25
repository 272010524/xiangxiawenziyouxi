namespace Xiuxian.Game.Abstractions.Shop;

public interface IShopService
{
    Task<string> ListPagesAsync(CancellationToken cancellationToken = default);
    Task<string> ShowPageAsync(string pageKey, CancellationToken cancellationToken = default);
    Task<string> ShowWanxianAsync(CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> BuyAsync(string wxId, string pageKey, string itemKey, int count, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ExchangeAsync(string wxId, string mode, long amount, CancellationToken cancellationToken = default);
}
