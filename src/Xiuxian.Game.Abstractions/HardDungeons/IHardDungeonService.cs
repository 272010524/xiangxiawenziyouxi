namespace Xiuxian.Game.Abstractions.HardDungeons;

public interface IHardDungeonService
{
    Task<string> ListHardDungeonsAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> CreateHardPartyAsync(string wxId, int dungeonId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> EnterHardDungeonAsync(string wxId, int dungeonId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> FightRoundAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ContinueHardDungeonAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ClaimHardDungeonAsync(string wxId, int dungeonId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ResetHardDungeonAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> DisbandHardDungeonAsync(string wxId, CancellationToken cancellationToken = default);
}
