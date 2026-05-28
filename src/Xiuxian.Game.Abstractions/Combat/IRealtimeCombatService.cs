namespace Xiuxian.Game.Abstractions.Combat;

public interface IRealtimeCombatService
{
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
