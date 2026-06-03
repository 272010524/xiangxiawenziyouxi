namespace Xiuxian.Game.Abstractions.RunRing;

public interface IRunRingService
{
    Task<string> ShowRunRingAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> SubmitRunRingAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> SubmitEquipmentForRunRingAsync(string wxId, int bagId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> SkipRunRingAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ResetRunRingAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> AdminClearRunRingAsync(string wxId, CancellationToken cancellationToken = default);
    Task RecordLilianMinutesAsync(string wxId, int minutes, CancellationToken cancellationToken = default);
    Task RecordExploreAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> RecordDisturbAsync(string wxId, string? targetWxId, CancellationToken cancellationToken = default);
    Task RecordAlchemyAsync(string wxId, CancellationToken cancellationToken = default);
    Task RecordForgeAsync(string wxId, CancellationToken cancellationToken = default);
    Task RecordDungeonClearAsync(string wxId, CancellationToken cancellationToken = default);
    Task RecordRefineAsync(string wxId, CancellationToken cancellationToken = default);
}
