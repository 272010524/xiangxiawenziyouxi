using System.Collections.Concurrent;

namespace Xiuxian.Game.Core.Battlefield;

public sealed class BattlefieldMatchStateStore
{
    private readonly object _lock = new();
    private readonly Dictionary<string, List<BattlefieldQueueEntry>> _queues = new(StringComparer.Ordinal);
    private readonly Dictionary<string, BattlefieldTeamState> _teams = new(StringComparer.Ordinal);
    private readonly Dictionary<string, BattlefieldMatchInstance> _matches = new(StringComparer.Ordinal);
    private readonly HashSet<string> _processedLockSlots = new(StringComparer.Ordinal);

    public void Enqueue(string slotKey, BattlefieldQueueEntry entry)
    {
        lock (_lock)
        {
            if (!_queues.TryGetValue(slotKey, out var list))
            {
                list = [];
                _queues[slotKey] = list;
            }
            list.RemoveAll(x => x.WxId == entry.WxId);
            list.Add(entry);
        }
    }

    public void Dequeue(string slotKey, string wxId)
    {
        lock (_lock)
        {
            if (_queues.TryGetValue(slotKey, out var list))
                list.RemoveAll(x => x.WxId == wxId);
        }
    }

    public IReadOnlyList<BattlefieldQueueEntry> GetQueue(string slotKey)
    {
        lock (_lock)
        {
            return _queues.TryGetValue(slotKey, out var list)
                ? list.ToList()
                : Array.Empty<BattlefieldQueueEntry>();
        }
    }

    public BattlefieldTeamState? GetTeam(string teamId)
    {
        lock (_lock)
            return _teams.TryGetValue(teamId, out var t) ? t : null;
    }

    public void SaveTeam(BattlefieldTeamState team)
    {
        lock (_lock)
            _teams[team.Id] = team;
    }

    public void RemoveTeam(string teamId)
    {
        lock (_lock)
            _teams.Remove(teamId);
    }

    public BattlefieldMatchInstance? GetMatch(string slotKey)
    {
        if (string.IsNullOrEmpty(slotKey)) return null;
        lock (_lock)
            return _matches.TryGetValue(slotKey, out var m) ? m : null;
    }

    public void SaveMatch(BattlefieldMatchInstance match)
    {
        lock (_lock)
            _matches[match.SlotKey] = match;
    }

    public bool TryMarkLockProcessed(string slotKey)
    {
        lock (_lock)
            return _processedLockSlots.Add(slotKey);
    }

    public IReadOnlyList<BattlefieldTeamState> GetTeamsForSlot(string slotKey)
    {
        lock (_lock)
            return _teams.Values.Where(t => t.SlotKey == slotKey).ToList();
    }

    public IReadOnlyList<BattlefieldMatchInstance> GetAllMatches()
    {
        lock (_lock)
            return _matches.Values.ToList();
    }
}
