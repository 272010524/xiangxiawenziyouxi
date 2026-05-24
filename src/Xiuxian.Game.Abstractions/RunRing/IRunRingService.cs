namespace Xiuxian.Game.Abstractions.RunRing;

public interface IRunRingService
{
    Task<string> ShowRunRingAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> SubmitRunRingAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ResetRunRingAsync(string wxId, CancellationToken cancellationToken = default);
}
