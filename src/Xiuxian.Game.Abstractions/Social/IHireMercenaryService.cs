namespace Xiuxian.Game.Abstractions.Social;

public interface IHireMercenaryService
{
    Task<string> ShowHireMenuAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> ActivateMercenaryAsync(string wxId, string mode, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> UseHireTokenAsync(string wxId, CancellationToken ct = default);
}
