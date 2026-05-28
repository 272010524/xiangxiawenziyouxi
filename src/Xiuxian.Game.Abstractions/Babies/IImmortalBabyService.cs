namespace Xiuxian.Game.Abstractions.Babies;

public interface IImmortalBabyService
{
    Task<string> ShowAsync(string wxId, CancellationToken ct = default);
    Task<string> ShowAttributesAsync(string wxId, CancellationToken ct = default);
    Task<string> ShowEquipmentAsync(string wxId, CancellationToken ct = default);
    Task<string> ShowPotentialAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> BirthAsync(string wxId, string name, string gender, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> RenameAsync(string wxId, string name, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> TrainAsync(string wxId, int spiritCrystals, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> FamilyJoyAsync(string wxId, int boundTianJing, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> AllocatePotentialAsync(string wxId, string stat, int points, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> ResetPotentialAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> EquipAsync(string wxId, int bagIndexOrId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> UnequipAsync(string wxId, string slot, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> JoinPartyAsync(string wxId, CancellationToken ct = default);
}
