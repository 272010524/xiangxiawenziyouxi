using System.Collections.Concurrent;
using Xiuxian.Game.Abstractions.Pipeline;

namespace Xiuxian.WeChat.Pipeline;

public sealed class HookPipelineDiagnostics : IHookPipelineDiagnostics
{
    private readonly ConcurrentQueue<HookPipelineEvent> _events = new();
    private readonly int _capacity;
    private long _totalReceived;
    private long _totalParseFailed;
    private long _totalFiltered;
    private long _totalDispatched;
    private long _totalFailed;

    public HookPipelineDiagnostics(int capacity = 50)
    {
        _capacity = Math.Max(10, capacity);
    }

    public void Record(HookPipelineEvent evt)
    {
        _events.Enqueue(evt);
        while (_events.Count > _capacity && _events.TryDequeue(out _)) { }

        if (evt.Stage == "inbound") Interlocked.Increment(ref _totalReceived);
        if (evt.Stage == "parse" && evt.Status == "failed") Interlocked.Increment(ref _totalParseFailed);
        if (evt.Stage == "filter" && evt.Status == "dropped") Interlocked.Increment(ref _totalFiltered);
        if (evt.Stage == "dispatch" && evt.Status == "success") Interlocked.Increment(ref _totalDispatched);
        if (evt.Status == "failed") Interlocked.Increment(ref _totalFailed);
    }

    public HookPipelineSnapshot Snapshot()
        => new(
            DateTimeOffset.UtcNow,
            _capacity,
            _events.Count,
            _events.ToArray(),
            Interlocked.Read(ref _totalReceived),
            Interlocked.Read(ref _totalParseFailed),
            Interlocked.Read(ref _totalFiltered),
            Interlocked.Read(ref _totalDispatched),
            Interlocked.Read(ref _totalFailed));
}
