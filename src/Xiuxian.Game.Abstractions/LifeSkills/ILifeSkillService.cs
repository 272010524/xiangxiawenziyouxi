namespace Xiuxian.Game.Abstractions.LifeSkills;

public interface ILifeSkillService
{
    Task<string> FormatLifeSkillsAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> FormatMiningAreasAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> FormatHerbAreasAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> FormatAlchemyBagAsync(string wxId, int page, CancellationToken cancellationToken = default);
    Task<string> FormatForgeBagAsync(string wxId, int page = 1, CancellationToken cancellationToken = default);
    Task<string> FormatMyPillsAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> MoveMineAreaAsync(string wxId, int areaId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> MoveHerbAreaAsync(string wxId, int areaId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> MineOnceAsync(string wxId, int slot, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> HerbOnceAsync(string wxId, int slot, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> AlchemyAsync(string wxId, int recipeId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> BatchAlchemyAsync(string wxId, int recipeId, int count, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ForgeAsync(string wxId, int recipeId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ForgeByRealmSlotAsync(string wxId, string realmKey, string slotType, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> UsePillAsync(string wxId, int recipeId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> StartMineAfkAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> StartHerbAfkAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> EndMineAfkAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> EndHerbAfkAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string? Reply)> TryAutoSettleGatherAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> GmSetLifeSkillAsync(string wxId, string skillName, int level, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> GmSetGatherStartedAsync(string wxId, string type, TimeSpan elapsed, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> GmGatherInstantAsync(string wxId, string type, int slot, int hours, CancellationToken cancellationToken = default);
}
