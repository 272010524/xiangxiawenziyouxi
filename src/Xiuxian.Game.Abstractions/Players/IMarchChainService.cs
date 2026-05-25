namespace Xiuxian.Game.Abstractions.Players;

public interface IMarchChainService
{
    Task TryContinueChainAfterSettleAsync(string wxId, CancellationToken cancellationToken = default);
}
