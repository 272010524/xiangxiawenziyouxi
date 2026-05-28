namespace Xiuxian.Game.Abstractions.Pipeline;

public sealed record HookPipelineEvent(
    DateTimeOffset Timestamp,
    string Stage,
    string Direction,
    string Status,
    string Source,
    string Message,
    long? DurationMs = null);

public sealed record HookPipelineSnapshot(
    DateTimeOffset GeneratedAt,
    int Capacity,
    int Count,
    IReadOnlyList<HookPipelineEvent> Events,
    long TotalReceived,
    long TotalParseFailed,
    long TotalFiltered,
    long TotalDispatched,
    long TotalFailed,
    DateTimeOffset? LastSuccessAt,
    DateTimeOffset? LastFailureAt,
    int ConsecutiveFailures,
    string? LastFailureStage);

public interface IHookPipelineDiagnostics
{
    void Record(HookPipelineEvent evt);
    HookPipelineSnapshot Snapshot();
}
