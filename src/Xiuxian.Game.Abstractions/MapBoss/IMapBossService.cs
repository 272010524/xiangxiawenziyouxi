namespace Xiuxian.Game.Abstractions.MapBoss;

public interface IMapBossService
{
    Task<(bool Ok, string Reply)> ChallengeBossAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ShowCodexAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ShowCodexBagAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ActivateCodexAsync(string wxId, int codexId, CancellationToken cancellationToken = default);
}
