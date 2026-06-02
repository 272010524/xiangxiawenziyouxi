namespace Xiuxian.Game.Abstractions.Gm;

public interface IGmOpsService
{
    Task<(bool Ok, string Reply)> AdjustAttributeAsync(
        string gmWxId, string targetKey, string attrLabel, string mode, long value,
        CancellationToken cancellationToken = default);

    Task<(bool Ok, string Reply)> AdjustCombatPowerAsync(
        string gmWxId, string targetKey, string mode, long value,
        CancellationToken cancellationToken = default);

    Task<(bool Ok, string Reply)> SetCultivationAsync(
        string gmWxId, string targetKey, string mode, long value,
        CancellationToken cancellationToken = default);

    Task<(bool Ok, string Reply)> SetLevelForTargetAsync(
        string gmWxId, string targetKey, int level,
        CancellationToken cancellationToken = default);

    Task<(bool Ok, string Reply)> AdjustLifeSkillAsync(
        string gmWxId, string targetKey, string skillLabel, string mode, int value,
        CancellationToken cancellationToken = default);

    Task<(bool Ok, string Reply)> AdjustRunCountAsync(
        string gmWxId, string targetKey, string runLabel, string mode, int value,
        CancellationToken cancellationToken = default);

    Task<(bool Ok, string Reply)> SetUnlimitedRunsAsync(
        string gmWxId, string targetKey, string? runLabel, bool enable,
        CancellationToken cancellationToken = default);

    Task<(bool Ok, string Reply)> AdjustTianjiPointsAsync(
        string gmWxId, string targetKey, string mode, int amount,
        CancellationToken cancellationToken = default);

    Task<(bool Ok, string Reply)> GmLevelUpAsync(
        string gmWxId, string targetKey, int count, string? realmBranchLabel,
        CancellationToken cancellationToken = default);

    Task<(bool Ok, string Reply)> SetBattlefieldRankAsync(
        string gmWxId, string targetKey, string rankSpec, int? stage, int? stars,
        CancellationToken cancellationToken = default);

    Task<(bool Ok, string Reply)> ConfigureBattlefieldRewardTestAsync(
        string gmWxId, string targetKey, string rewardKind, string action,
        CancellationToken cancellationToken = default);
}
