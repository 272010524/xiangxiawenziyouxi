using System.Collections.Concurrent;

namespace Xiuxian.Game.Core.Battlefield;

public sealed class BattlefieldCombatStateStore
{
    private readonly object _lock = new();
    private readonly Dictionary<string, BattlefieldCombatInstance> _combats = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _wxToCombat = new(StringComparer.Ordinal);
    private readonly HashSet<string> _startedMatchKeys = new(StringComparer.Ordinal);

    public BattlefieldCombatInstance? GetCombat(string combatId)
    {
        lock (_lock)
            return _combats.TryGetValue(combatId, out var c) ? c : null;
    }

    public BattlefieldCombatInstance? GetCombatByWxId(string wxId)
    {
        lock (_lock)
        {
            if (!_wxToCombat.TryGetValue(wxId, out var id)) return null;
            return _combats.TryGetValue(id, out var c) ? c : null;
        }
    }

    public void SaveCombat(BattlefieldCombatInstance combat)
    {
        lock (_lock)
        {
            _combats[combat.CombatId] = combat;
            foreach (var p in combat.Participants.Where(x => x.WxId is not null))
                _wxToCombat[p.WxId!] = combat.CombatId;
        }
    }

    public void RemoveCombat(string combatId)
    {
        lock (_lock)
        {
            if (!_combats.TryGetValue(combatId, out var c)) return;
            foreach (var p in c.Participants.Where(x => x.WxId is not null))
                _wxToCombat.Remove(p.WxId!);
            _combats.Remove(combatId);
        }
    }

    public IReadOnlyList<BattlefieldCombatInstance> GetAllCombats()
    {
        lock (_lock)
            return _combats.Values.ToList();
    }

    public bool TryMarkMatchCombatStarted(string matchKey) =>
        _startedMatchKeys.Add(matchKey);
}
