namespace Xiuxian.Game.Abstractions.Battlefield;

public interface IBattlefieldMatchService
{
    Task<(bool Ok, string Reply)> StartMatchAsync(string wxId, string? sourceChatId = null, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> CancelMatchAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> CreateTeamAsync(string wxId, string? sourceChatId = null, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> InviteAsync(string inviterWxId, string targetWxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> AcceptTeamAsync(string wxId, string? sourceChatId = null, CancellationToken cancellationToken = default);
    Task<string> ShowTeamAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> DisbandTeamAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> LeaveTeamAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> KickMemberAsync(string leaderWxId, int slotIndex, CancellationToken cancellationToken = default);
    Task<string> ShowFriendlyTeamAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ShowEnemyTeamAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ShowPreBattleDataAsync(string wxId, CancellationToken cancellationToken = default);
    (bool Blocked, string Message) TryBlockCombatActivity(string wxId);
}
