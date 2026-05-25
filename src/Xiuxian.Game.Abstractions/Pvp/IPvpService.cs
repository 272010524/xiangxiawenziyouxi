namespace Xiuxian.Game.Abstractions.Pvp;

public interface IPvpService
{
    Task<string> QueryRedNamesAsync(CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> CheckMyRedNameAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> UsePardonAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> WildernessPkAsync(string wxId, long targetUid, CancellationToken cancellationToken = default);
}
