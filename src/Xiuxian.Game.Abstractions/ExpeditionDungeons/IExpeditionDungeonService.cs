namespace Xiuxian.Game.Abstractions.ExpeditionDungeons;

public interface IExpeditionDungeonService
{
    Task<string> ListAsync(string wxId, bool hard, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> CreatePartyAsync(string wxId, int dungeonId, bool hard, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> EnterAsync(string wxId, int dungeonId, bool hard, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> FightRoundAsync(string wxId, bool hard, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ContinueAsync(string wxId, bool hard, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> DisbandAsync(string wxId, bool hard, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> BuyWeeklyRunAsync(string wxId, bool hard, CancellationToken cancellationToken = default);
    /// <summary>征伐副本队伍已创建时，队长发【进入副本】无编号则走此入口。</summary>
    Task<(bool Ok, string Reply)> TryEnterPreparedAsync(string wxId, CancellationToken cancellationToken = default);
}
