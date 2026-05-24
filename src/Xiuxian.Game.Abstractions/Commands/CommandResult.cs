namespace Xiuxian.Game.Abstractions.Commands;

public sealed class CommandResult
{
    public bool Handled { get; init; }
    public string? ReplyText { get; init; }
    public bool SuppressDefaultReply { get; init; }

    public static CommandResult NotHandled() => new() { Handled = false };

    public static CommandResult Reply(string text) =>
        new() { Handled = true, ReplyText = text };
}
