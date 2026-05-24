namespace Xiuxian.Game.Abstractions.Treasures;

public interface ITreasureService
{
    Task<string> ShowTreasuresAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ShowBagAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> EquipAsync(string wxId, int slot, int bagIndex, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> UpgradeAsync(string wxId, int slot, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> SetBenmingAsync(string wxId, int slot, CancellationToken cancellationToken = default);
}
