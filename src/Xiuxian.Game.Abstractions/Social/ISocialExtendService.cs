namespace Xiuxian.Game.Abstractions.Social;

public interface ISocialExtendService
{
    Task<(bool Ok, string Reply)> UseDelayTokenAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> BuyNobilityAsync(string wxId, string tierKey, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> MarryAsync(string wxId, long targetPlayerId, CancellationToken cancellationToken = default);
    Task<string> ShowNobilityListAsync(CancellationToken cancellationToken = default);
}
