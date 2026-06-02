using System.Collections.Concurrent;

namespace Xiuxian.Game.Core.Kunlun.Trial;

public sealed class KunlunTrialMatchStore
{
    private readonly ConcurrentDictionary<string, ConcurrentQueue<KunlunTrialMatchTicket>> _queues = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, KunlunTrialPendingMatch> _pending = new(StringComparer.OrdinalIgnoreCase);

    public void Enqueue(KunlunTrialMatchTicket ticket)
    {
        var q = _queues.GetOrAdd(ticket.Mode, _ => new ConcurrentQueue<KunlunTrialMatchTicket>());
        q.Enqueue(ticket);
    }

    public bool TryDequeue(string mode, string wxId, out KunlunTrialMatchTicket? ticket)
    {
        ticket = null;
        if (!_queues.TryGetValue(mode, out var q)) return false;
        var list = q.ToArray();
        foreach (var t in list)
        {
            if (!string.Equals(t.WxId, wxId, StringComparison.Ordinal)) continue;
            var rebuilt = new ConcurrentQueue<KunlunTrialMatchTicket>();
            var removed = false;
            foreach (var x in list)
            {
                if (!removed && string.Equals(x.WxId, wxId, StringComparison.Ordinal))
                {
                    ticket = x;
                    removed = true;
                    continue;
                }
                rebuilt.Enqueue(x);
            }
            _queues[mode] = rebuilt;
            return removed;
        }
        return false;
    }

    public KunlunTrialMatchTicket? TryTakeOpponent(string mode, string wxId)
    {
        if (!_queues.TryGetValue(mode, out var q)) return null;
        var list = q.ToArray();
        var opponent = list.FirstOrDefault(t => !string.Equals(t.WxId, wxId, StringComparison.Ordinal));
        if (opponent is null) return null;
        TryDequeue(mode, opponent.WxId, out _);
        return opponent;
    }

    public IReadOnlyList<KunlunTrialMatchTicket> SnapshotQueue(string mode) =>
        _queues.TryGetValue(mode, out var q) ? q.ToArray() : [];

    public void SavePending(KunlunTrialPendingMatch match) => _pending[match.TrialId] = match;

    public KunlunTrialPendingMatch? GetPending(string trialId) =>
        _pending.TryGetValue(trialId, out var m) ? m : null;

    public KunlunTrialPendingMatch? FindPendingByWxId(string wxId) =>
        _pending.Values.FirstOrDefault(m =>
            m.Roster.Any(r => string.Equals(r.WxId, wxId, StringComparison.Ordinal))
            || m.Tickets.Any(t => string.Equals(t.WxId, wxId, StringComparison.Ordinal)));

    public void RemovePending(string trialId) => _pending.TryRemove(trialId, out _);
}
