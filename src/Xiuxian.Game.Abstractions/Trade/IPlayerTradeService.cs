namespace Xiuxian.Game.Abstractions.Trade;

public interface IPlayerTradeService
{
    Task<string> ShowTradeHelpAsync(string wxId, CancellationToken ct = default);
    Task<string> ListMyTradesAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> CreateTradeAsync(
        string fromWxId, long toUid, string offerSpec, string? requestSpec, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> AcceptTradeAsync(string wxId, long tradeId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> CancelTradeAsync(string wxId, long tradeId, CancellationToken ct = default);
}
