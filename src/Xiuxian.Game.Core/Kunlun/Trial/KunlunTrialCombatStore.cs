using System.Collections.Concurrent;

namespace Xiuxian.Game.Core.Kunlun.Trial;

public sealed class KunlunTrialCombatStore
{
    private readonly ConcurrentDictionary<string, KunlunTrialCombatInstance> _combats = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, string> _wxToCombat = new(StringComparer.Ordinal);

    public KunlunTrialCombatInstance? GetCombat(string trialId) =>
        _combats.TryGetValue(trialId, out var c) ? c : null;

    public KunlunTrialCombatInstance? GetCombatByWxId(string wxId) =>
        _wxToCombat.TryGetValue(wxId, out var id) ? GetCombat(id) : null;

    public void SaveCombat(KunlunTrialCombatInstance combat)
    {
        _combats[combat.TrialId] = combat;
        foreach (var p in combat.Participants.Where(x => !string.IsNullOrEmpty(x.WxId)))
            _wxToCombat[p.WxId!] = combat.TrialId;
    }

    public void RemoveCombat(string trialId)
    {
        if (!_combats.TryRemove(trialId, out var combat)) return;
        foreach (var p in combat.Participants.Where(x => !string.IsNullOrEmpty(x.WxId)))
            _wxToCombat.TryRemove(p.WxId!, out _);
    }

    public IEnumerable<KunlunTrialCombatInstance> GetAllCombats() => _combats.Values;
}
