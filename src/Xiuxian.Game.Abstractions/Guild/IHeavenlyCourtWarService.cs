namespace Xiuxian.Game.Abstractions.Guild;

public interface IHeavenlyCourtWarService
{
    Task<string> ShowMenuAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> RegisterAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> EnterBattleAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> AttackPlayerAsync(string wxId, long targetUid, CancellationToken ct = default);
    Task<string> ShowDamageBoardAsync(string wxId, CancellationToken ct = default);
    Task ProcessTickAsync(CancellationToken ct = default);
}
