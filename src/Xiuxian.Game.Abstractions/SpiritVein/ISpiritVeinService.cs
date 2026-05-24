namespace Xiuxian.Game.Abstractions.SpiritVein;

public interface ISpiritVeinService
{
    Task<string> ShowSpiritVeinAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ContendSlotAsync(string wxId, int slotIndex, CancellationToken cancellationToken = default);
    Task<string> LeaderboardAsync(string wxId, CancellationToken cancellationToken = default);
    Task<int> GetPlayerAfkBonusPercentAsync(string wxId, CancellationToken cancellationToken = default);
}
