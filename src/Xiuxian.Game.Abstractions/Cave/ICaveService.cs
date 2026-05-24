namespace Xiuxian.Game.Abstractions.Cave;

public interface ICaveService
{
    Task<string> ShowCaveAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> UpgradeCaveAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> UpgradeSpiritArrayAsync(string wxId, CancellationToken cancellationToken = default);
}
