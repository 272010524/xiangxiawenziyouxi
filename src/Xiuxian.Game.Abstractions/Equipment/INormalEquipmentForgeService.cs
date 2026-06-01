namespace Xiuxian.Game.Abstractions.Equipment;

public interface INormalEquipmentForgeService
{
    Task<string> FormatForgeMenuAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ForgeAsync(string wxId, string realmKey, string slotLabel, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> GmGrantEquipmentAsync(string gmWxId, string targetKey, string realmKey, string grade, string slotLabel, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> GmDeleteEquipmentAsync(string gmWxId, string targetKey, int bagIndex, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> GmClearEquipmentBagAsync(string gmWxId, string targetKey, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> UnequipAsync(string wxId, int bagIndex, CancellationToken cancellationToken = default);
}
