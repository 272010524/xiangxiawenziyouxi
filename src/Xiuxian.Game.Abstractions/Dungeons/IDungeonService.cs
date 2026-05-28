namespace Xiuxian.Game.Abstractions.Dungeons;

public interface IDungeonService
{
    Task<string> ListDungeonsAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ListDungeonsAsync(string wxId, int page, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> EnterDungeonAsync(string wxId, int dungeonId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> PrepareDungeonPartyAsync(string wxId, int dungeonId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> EnterPreparedDungeonAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> StartPreparedDungeonChallengeAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> SweepDungeonAsync(string wxId, int dungeonId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ClaimDungeonAsync(string wxId, CancellationToken cancellationToken = default);
}
