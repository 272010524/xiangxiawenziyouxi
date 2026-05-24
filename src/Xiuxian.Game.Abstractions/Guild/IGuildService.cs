namespace Xiuxian.Game.Abstractions.Guild;

public interface IGuildService
{
    Task<string> ShowGuildAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> CreateGuildAsync(string wxId, string name, CancellationToken cancellationToken = default);
    Task<string> ListGuildsAsync(CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> JoinGuildAsync(string wxId, long guildId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> DonateAsync(string wxId, int crystalUnits, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> LeaveGuildAsync(string wxId, CancellationToken cancellationToken = default);
}
