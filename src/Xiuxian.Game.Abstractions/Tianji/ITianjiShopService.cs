namespace Xiuxian.Game.Abstractions.Tianji;

public interface ITianjiShopService
{
    Task<string> FormatMenuAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ExchangeAsync(string wxId, int entryId, int count, CancellationToken cancellationToken = default);
}
