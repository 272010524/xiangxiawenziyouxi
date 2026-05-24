namespace Xiuxian.Game.Abstractions.Commands;

public interface ICommandRouter
{
    Task<CommandResult> DispatchAsync(CommandContext context, CancellationToken cancellationToken);
}
