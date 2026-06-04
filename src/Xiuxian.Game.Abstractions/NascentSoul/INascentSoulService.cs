namespace Xiuxian.Game.Abstractions.NascentSoul;

public interface INascentSoulService
{
    Task<string> ShowNascentSoulAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ShowRealmAsync(string wxId, int page, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> LevelUpNascentAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> RefineRealmAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> RerefineRealmAsync(string wxId, int tier, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> DinglingRerefineAsync(string wxId, int tier, IReadOnlyList<string> lockKeys, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ExploreAsync(string wxId, int mapId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ResolveExploreChoiceAsync(string wxId, int choiceIndex, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> BatchExploreAsync(string wxId, int mapId, CancellationToken cancellationToken = default);
    Task<string> ShowRelicListAsync(string wxId, int? levelFilter, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> SignupRelicAsync(string wxId, long roomId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ClaimRelicAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> DisturbAsync(string wxId, string? targetWxId, CancellationToken cancellationToken = default);
    Task<string> ShowXianYuanAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> IdentifyXianYuanAsync(string wxId, int count, CancellationToken cancellationToken = default);
}
