namespace Xiuxian.Game.Abstractions.Conquest;

public interface IConquestBeastService
{
    bool IsActive { get; }

    Task<string> ShowHomeAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ShowBattleStatusAsync(string wxId, CancellationToken cancellationToken = default);

    Task<(bool Ok, string Reply)> BattleViaMercenaryAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> BattleViaSummonAsync(string wxId, CancellationToken cancellationToken = default);
}
