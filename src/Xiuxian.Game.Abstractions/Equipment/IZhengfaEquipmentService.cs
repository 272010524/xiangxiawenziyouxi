namespace Xiuxian.Game.Abstractions.Equipment;

public interface IZhengfaEquipmentService
{
    Task<string> ShowMyEquipmentAsync(string wxId, CancellationToken ct = default);
    Task<string> ShowEquipmentBagAsync(string wxId, int page = 1, CancellationToken ct = default);
    Task<string> ShowEquipmentGuideAsync(CancellationToken ct = default);
    Task<string> ShowAffixMenuAsync(string wxId, CancellationToken ct = default);
    Task<string> ShowRefinePanelAsync(string wxId, CancellationToken ct = default);
    Task<string> ShowOreShopAsync(CancellationToken ct = default);
    Task<(bool Ok, string Reply)> EquipFromBagAsync(string wxId, int bagId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> RefineByIndexAsync(string wxId, int bagId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> AffixEquipAsync(string wxId, string slotKey, int tier, string? tierLabel = null, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> MergeAffixAsync(string wxId, int tier, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> SmeltAsync(string wxId, int bagId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> BulkSmeltAsync(string wxId, string? realmFilter, CancellationToken ct = default);
    Task<string> ShowTransferMenuAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> TransferPutSourceAsync(string wxId, int bagId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> TransferPutTargetAsync(string wxId, int bagId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> TransferClearAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> TransferExecuteAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> ToggleRefineAsync(string wxId, bool enable, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> ToggleAffixAsync(string wxId, bool enable, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> BuyOreAsync(string wxId, int oreId, int count, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> ReforgeSetRandomAsync(string wxId, int bagId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> ReforgeSetTargetedAsync(string wxId, int bagId, string setLabel, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> ExploreSecretRealmAsync(string wxId, int mapId, CancellationToken ct = default);
}
