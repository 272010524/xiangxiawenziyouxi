namespace Xiuxian.Game.Abstractions.Guild;

public interface IGuildWarService
{
    Task<string> ShowWarMenuAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> RegisterWarAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ShowSeasonBoardAsync(CancellationToken cancellationToken = default);
    Task ProcessSeasonTickAsync(CancellationToken cancellationToken = default);
}
