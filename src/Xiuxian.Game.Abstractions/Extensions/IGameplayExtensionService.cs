namespace Xiuxian.Game.Abstractions.Extensions;

public interface IGameplayExtensionService
{
    Task<string> ShowHardMapsAsync(string wxId, int page, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> MoveHardMapAsync(string wxId, int mapId, CancellationToken ct = default);
    Task<string> ShowZodiacAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> ComposeZodiacAsync(string wxId, string signKey, CancellationToken ct = default);
    Task<string> ShowDivineWeaponsAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> ForgeDivineWeaponAsync(string wxId, string weaponKey, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> ExchangeXianYuAsync(string wxId, string mode, long amount, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> UseHireTokenAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> UseConsumableAsync(string wxId, string itemKey, CancellationToken ct = default);
    Task<string> ShowEnemiesAsync(string wxId, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> SetBountyAsync(string wxId, long targetUid, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> ChaseEnemyAsync(string wxId, long targetUid, CancellationToken ct = default);
    Task<string> ShowNameCardAsync(string wxId, long? targetUid, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> PlayGomokuAsync(string wxId, string move, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> SignInImageAsync(string wxId, CancellationToken ct = default);
}
