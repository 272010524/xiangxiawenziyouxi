namespace Xiuxian.Game.Abstractions.Equipment;

public interface IEquipmentRefineService
{
    Task<(bool Ok, string Reply)> RefineWeaponAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> AffixArmorAsync(string wxId, CancellationToken cancellationToken = default);
}
