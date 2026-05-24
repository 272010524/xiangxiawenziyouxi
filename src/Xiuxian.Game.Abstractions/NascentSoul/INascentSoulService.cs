namespace Xiuxian.Game.Abstractions.NascentSoul;

public interface INascentSoulService
{
    Task<string> ShowNascentSoulAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> LevelUpNascentAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> RefineRealmAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ExploreAsync(string wxId, int mapId, CancellationToken cancellationToken = default);
    Task<string> ShowXianYuanAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> IdentifyXianYuanAsync(string wxId, CancellationToken cancellationToken = default);
}
