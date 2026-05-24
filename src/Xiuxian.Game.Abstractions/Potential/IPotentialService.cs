namespace Xiuxian.Game.Abstractions.Potential;

public interface IPotentialService
{
    Task<string> ShowPotentialAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ShowPotentialHelpAsync(CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> AllocateAsync(string wxId, string stat, int amount, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> RespecAsync(string wxId, CancellationToken cancellationToken = default);
}
