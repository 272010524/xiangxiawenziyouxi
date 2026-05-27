namespace Xiuxian.Game.Abstractions.Farm;

public interface IFarmService
{
    Task<string> ShowFarmAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> PlantAsync(string wxId, int slot, string seedKey, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> PlantAllAsync(string wxId, string seedKey, string? herbName = null, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> HarvestAllAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ClaimDailySeedsAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> GmAcceleratePlotAsync(string wxId, int slot, int hours, CancellationToken cancellationToken = default);
}
