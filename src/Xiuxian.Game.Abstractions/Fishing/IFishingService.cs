namespace Xiuxian.Game.Abstractions.Fishing;

public interface IFishingService
{
    Task<string> ShowFishingAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> CastAsync(string wxId, int zoneId, CancellationToken cancellationToken = default);
}
