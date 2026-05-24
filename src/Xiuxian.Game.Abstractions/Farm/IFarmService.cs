namespace Xiuxian.Game.Abstractions.Farm;

public interface IFarmService
{
    Task<string> ShowFarmAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> PlantAsync(string wxId, int slot, string seedKey, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> HarvestAllAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ClaimDailySeedsAsync(string wxId, CancellationToken cancellationToken = default);
}
