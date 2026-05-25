namespace Xiuxian.Game.Abstractions.Social;

public interface IXianNuService
{
    Task<string> ShowMenuAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> BuyContractAsync(string wxId, long targetUid, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> RansomSelfAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ReleaseSlaveAsync(string wxId, long slaveUid, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> Challenge3v3Async(string wxId, long targetUid, long betCrystals, CancellationToken cancellationToken = default);
}
