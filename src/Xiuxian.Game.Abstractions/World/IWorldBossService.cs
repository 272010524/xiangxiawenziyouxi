namespace Xiuxian.Game.Abstractions.World;

public interface IWorldBossService
{
    Task<string> ShowStatusAsync(CancellationToken ct = default);
    Task<(bool Ok, string Reply)> AttackAsync(string wxId, CancellationToken ct = default);
    Task<bool> TickSpawnAsync(CancellationToken ct = default);
}
