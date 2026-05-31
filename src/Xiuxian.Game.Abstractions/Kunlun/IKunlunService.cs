namespace Xiuxian.Game.Abstractions.Kunlun;

public interface IKunlunService
{
    Task<string> ShowKunlunAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ShowDonateMenuAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ShowDonateCategoryAsync(string wxId, string categoryKey, int page, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> DonateEquipmentAsync(string wxId, int bagIndex, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> BatchDonateEquipmentAsync(string wxId, string? realmTag, bool sOnly, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> DonateMaterialAsync(string wxId, string categoryKey, int listIndex, int count, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> BatchDonateMaterialOneAsync(string wxId, string categoryKey, int listIndex, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> BatchDonateMaterialAllAsync(string wxId, string categoryKey, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ExchangeAsync(string wxId, int itemId, int count, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ClaimWeeklyAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> UseReputationChestAsync(string wxId, int count, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> UseReputationChestByBagAsync(string wxId, int bagIndex, int count, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> CultivateAsync(string wxId, int hours, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> DonateCrystalsAsync(string wxId, int units, CancellationToken cancellationToken = default);
}
