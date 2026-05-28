using System.Collections.Concurrent;
using System.Text.RegularExpressions;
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
    private long _consecutiveFailures;
    private DateTimeOffset? _lastSuccessAt;
    private DateTimeOffset? _lastFailureAt;
    private string? _lastFailureStage;
    private static readonly Regex SensitiveRegex = new(
        @"(?i)(token|authorization|cookie|openid|userid|chatroom|phone|mobile)\s*[:=]\s*([^\s,;]+)",
        RegexOptions.Compiled);

    public HookPipelineDiagnostics(int capacity = 50)
    {
        _capacity = Math.Max(10, capacity);
    }

    public void Record(HookPipelineEvent evt)
    {
        try
        {
            var safeEvent = evt with { Message = MaskSensitive(evt.Message) };
            _events.Enqueue(safeEvent);
            while (_events.Count > _capacity && _events.TryDequeue(out _)) { }

            if (evt.Stage == "inbound") Interlocked.Increment(ref _totalReceived);
            if (evt.Stage == "parse" && evt.Status == "failed") Interlocked.Increment(ref _totalParseFailed);
            if (evt.Stage == "filter" && evt.Status == "dropped") Interlocked.Increment(ref _totalFiltered);
            if (evt.Stage == "dispatch" && evt.Status == "success") Interlocked.Increment(ref _totalDispatched);
            if (evt.Status == "failed")
            {
                Interlocked.Increment(ref _totalFailed);
                Interlocked.Increment(ref _consecutiveFailures);
                _lastFailureAt = evt.Timestamp;
                _lastFailureStage = evt.Stage;
            }
            else
            {
                Interlocked.Exchange(ref _consecutiveFailures, 0);
                _lastSuccessAt = evt.Timestamp;
            }
        }
        catch
        {
            // diagnostics is best-effort and must never break business path
        }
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
            Interlocked.Read(ref _totalFailed),
            _lastSuccessAt,
            _lastFailureAt,
            (int)Interlocked.Read(ref _consecutiveFailures),
            _lastFailureStage);

    private static string MaskSensitive(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return message;
        var masked = SensitiveRegex.Replace(message, m => $"{m.Groups[1].Value}=***");
        if (masked.Length > 220) masked = masked[..220] + "...";
        return masked;
    }
}
