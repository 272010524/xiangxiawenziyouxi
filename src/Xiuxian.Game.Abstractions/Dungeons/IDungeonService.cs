namespace Xiuxian.Game.Abstractions.Dungeons;

public interface IDungeonService
{
    Task<string> ListDungeonsAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> EnterDungeonAsync(string wxId, int dungeonId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ClaimDungeonAsync(string wxId, CancellationToken cancellationToken = default);
}
