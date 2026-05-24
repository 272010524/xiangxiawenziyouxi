namespace Xiuxian.Game.Abstractions.Kunlun;

public interface IKunlunService
{
    Task<string> ShowKunlunAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> DonateAsync(string wxId, int units, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ExchangeAsync(string wxId, int itemId, int count, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> CultivateAsync(string wxId, int hours, CancellationToken cancellationToken = default);
}
