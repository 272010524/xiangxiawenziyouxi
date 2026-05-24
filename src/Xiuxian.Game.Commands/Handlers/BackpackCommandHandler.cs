using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Players;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class BackpackCommandHandler(IPlayerService players) : ICommandHandler
{
    public string Name => "背包";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var text = await players.FormatBackpackAsync(context.Message.SenderWxId, cancellationToken);
        return CommandResult.Reply(text);
    }
}
