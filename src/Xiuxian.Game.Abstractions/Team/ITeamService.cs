namespace Xiuxian.Game.Abstractions.Team;

public interface ITeamService
{
    Task<(bool Ok, string Reply)> CreatePartyAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> InviteMemberAsync(string wxId, long targetPlayerId, CancellationToken cancellationToken = default);
    Task<string> ShowPartyAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> LeavePartyAsync(string wxId, CancellationToken cancellationToken = default);
}
