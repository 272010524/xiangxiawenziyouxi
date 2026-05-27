namespace Xiuxian.Game.Abstractions.Players;

public interface IPlayerService
{
    Task<PlayerSnapshot?> GetByWxIdAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Created, PlayerSnapshot Player, string? Error)> RegisterAsync(
        string wxId, string displayName, string gender, CancellationToken cancellationToken = default);
    Task<bool> IsRegisteredAsync(string wxId, CancellationToken cancellationToken = default);
    Task<bool> HasBasicSpiritRootAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Success, string? Reply)> TryLevelUpAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Success, string? Reply)> StartAfkAsync(string wxId, string afkType, int? mapId, CancellationToken cancellationToken = default);
    Task<(bool Success, string? Reply)> EndAfkAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Success, string Reply)> MoveCaveAsync(string wxId, CancellationToken cancellationToken = default);
    Task<bool> MoveMapAsync(string wxId, int mapId, CancellationToken cancellationToken = default);
    Task<string> FormatAttributesAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> FormatBackpackAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> FormatMapListAsync(string wxId, int page, CancellationToken cancellationToken = default);
    Task<string> FormatStatusAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ClaimNewbieGiftAsync(string wxId, CancellationToken cancellationToken = default);
    Task MarkMapBossClearedAsync(string wxId, int mapId, CancellationToken cancellationToken = default);
}
