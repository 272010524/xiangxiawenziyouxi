namespace Xiuxian.Game.Abstractions.Equipment;

public interface IArtifactEquipmentService
{
    Task<string> ShowMenuAsync(CancellationToken ct = default);
    Task<string> ShowBlankForgeAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> PutBlankMaterialAsync(string wxId, int slot, int bagId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> ClearBlankForgeAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> FinishBlankForgeAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> ForgeArtifactAsync(string wxId, string realmKey, string slotLabel, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> ForgeSetArtifactAsync(string wxId, string realmKey, string slotLabel, string? setKey, CancellationToken ct = default);
    Task<string> ShowGrowthTransferAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> PutGrowthTransferAsync(string wxId, int slot, int bagId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> ExecuteGrowthTransferAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> FuseGrowthAsync(string wxId, int equippedBagId, int feedBagId, CancellationToken ct = default);
}
