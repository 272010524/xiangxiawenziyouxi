namespace Xiuxian.Game.Abstractions.Trade;

public interface ITradeMarketService
{
    Task<string> ShowMarketHelpAsync(CancellationToken ct = default);
    Task<string> ListMarketAsync(int page, string? filterItem, CancellationToken ct = default);
    Task<string> ListMyOrdersAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> PostSellOrderAsync(string wxId, string itemKey, int qty, long totalPrice, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> PostBuyOrderAsync(string wxId, string itemKey, int qty, long totalPrice, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> BuyOrderAsync(string wxId, long orderId, int qty, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> CancelOrderAsync(string wxId, long orderId, CancellationToken ct = default);
}
