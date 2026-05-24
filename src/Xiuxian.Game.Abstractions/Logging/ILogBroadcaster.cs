namespace Xiuxian.Game.Abstractions.Logging;

public enum LogCategory
{
    System,
    HookRecv,
    HookSend,
    Game,
    Database,
    Admin
}

public sealed record LogEntry(
    DateTimeOffset Timestamp,
    LogCategory Category,
    string Level,
    string Message,
    string? Detail = null);

public interface ILogBroadcaster
{
    void Publish(LogEntry entry);
    IAsyncEnumerable<LogEntry> SubscribeAsync(CancellationToken cancellationToken);
}
