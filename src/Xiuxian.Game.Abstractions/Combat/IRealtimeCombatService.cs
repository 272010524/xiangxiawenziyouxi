namespace Xiuxian.Game.Abstractions.Combat;

public interface IRealtimeCombatService
{
    Task<(bool Ok, string Reply)> StartHardDungeonFightAsync(string leaderWxId, int dungeonId, int bossIndex, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> StartExpeditionFightAsync(string leaderWxId, string campaignKey, int bossIndex, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> StartExpeditionDungeonFightAsync(
        string leaderWxId, int dungeonId, long bossPower, bool hard, CancellationToken cancellationToken = default);
    Task<RealtimeBattleResult?> ConsumeBattleResultAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Handled, string? Reply)> TryHandleCombatInputAsync(
        string wxId, string inputText, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> StartBossFightAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> StartRunRingTaofaAsync(string wxId, CancellationToken cancellationToken = default);
    Task<bool> IsInRunRingTaofaAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> StartArenaFightAsync(string wxId, string targetNick, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> StartRaidFightAsync(string wxId, long targetUid, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> StartXianNuDuelAsync(string wxId, long opponentUid, long betCrystals, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> StartLundaoFightAsync(string wxId, string opponentName, long opponentPower, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> StartWildernessPkFightAsync(string wxId, long targetUid, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> StartDuelFightAsync(string challengerWxId, string targetWxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> StartDungeonFightAsync(string leaderWxId, long partyId, int dungeonId, CancellationToken cancellationToken = default);
    Task<string?> GetDungeonCombatStatusAsync(string wxId, CancellationToken cancellationToken = default);
    Task<bool> IsInCombatAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ForfeitAsync(string wxId, CancellationToken cancellationToken = default);
}

public sealed record RealtimeBattleResult(
    string Flow,
    bool Win,
    int BossIndex,
    int? DungeonId = null,
    string? CampaignKey = null,
    bool RewardsSettled = false,
    string? VictorySummary = null);
