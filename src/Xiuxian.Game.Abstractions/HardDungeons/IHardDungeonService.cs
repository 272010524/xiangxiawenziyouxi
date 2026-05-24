namespace Xiuxian.Game.Abstractions.HardDungeons;

public interface IHardDungeonService
{
    Task<string> ListHardDungeonsAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> EnterHardDungeonAsync(string wxId, int dungeonId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> FightRoundAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ClaimHardDungeonAsync(string wxId, CancellationToken cancellationToken = default);
}
