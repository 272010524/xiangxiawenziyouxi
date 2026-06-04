using System.Collections.Concurrent;

namespace Xiuxian.Game.Core.Conquest;

public sealed class ConquestBeastParticipationStore
{
    private readonly ConcurrentDictionary<string, ConquestBeastParticipationSession> _byBattleId = new();
    private readonly ConcurrentDictionary<string, string> _chatToBattleId = new(StringComparer.Ordinal);

    public bool TryAdd(ConquestBeastParticipationSession session)
    {
        if (!_byBattleId.TryAdd(session.BattleId, session)) return false;
        if (!string.IsNullOrWhiteSpace(session.ChatId))
            _chatToBattleId[session.ChatId] = session.BattleId;
        return true;
    }

    public ConquestBeastParticipationSession? GetByBattleId(string battleId) =>
        _byBattleId.GetValueOrDefault(battleId);

    public ConquestBeastParticipationSession? GetActiveByChatId(string? chatId)
    {
        if (string.IsNullOrWhiteSpace(chatId)) return null;
        if (!_chatToBattleId.TryGetValue(chatId, out var id)) return null;
        var s = GetByBattleId(id);
        if (s is null || s.Settled)
        {
            _chatToBattleId.TryRemove(chatId, out _);
            return null;
        }
        return s;
    }

    public void Remove(ConquestBeastParticipationSession session)
    {
        _byBattleId.TryRemove(session.BattleId, out _);
        if (!string.IsNullOrWhiteSpace(session.ChatId))
            _chatToBattleId.TryRemove(session.ChatId, out _);
    }

    public ConquestBeastParticipationSession? FindActiveByWxId(string wxId) =>
        _byBattleId.Values.FirstOrDefault(s => !s.Settled && s.Participants.ContainsKey(wxId));
}

public sealed class ConquestBeastParticipationSession
{
    public string BattleId { get; init; } = "";
    public string HostWxId { get; init; } = "";
    public string? ChatId { get; init; }
    public string HostNick { get; init; } = "";
    public string BeastName { get; set; } = "";
    public int BeastLevel { get; set; }
    public long BeastMaxHp { get; set; }
    public long BeastHp { get; set; }
    public long BeastAttack { get; set; }
    public long BeastDefense { get; set; }
    public DateTimeOffset StartedAt { get; init; }
    public DateTimeOffset EndsAt { get; init; }
    public ConquestBeastExpMode ExpMode { get; init; }
    public bool Settled { get; set; }
    public Dictionary<string, ConquestBeastParticipant> Participants { get; } = new(StringComparer.Ordinal);
}

public sealed class ConquestBeastParticipant
{
    public string WxId { get; init; } = "";
    public string Nick { get; set; } = "";
    public long MaxHp { get; set; }
    public long Hp { get; set; }
    public long DamageDealt { get; set; }
    public bool Dead { get; set; }
    public DateTimeOffset? LastReviveAt { get; set; }
    public long CultivationAwarded { get; set; }
}
