namespace Xiuxian.Game.Abstractions.Tokens;

public interface ITokenService
{
    Task<(bool Ok, string Reply)> UseDelayTokenAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> UseShikongTokenAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> StartMarchChainAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> StopMarchChainAsync(string wxId, CancellationToken cancellationToken = default);
}
