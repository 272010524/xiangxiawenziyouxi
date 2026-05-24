using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Players;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class CaveCommandHandler(IPlayerService players) : ICommandHandler
{
    public string Name => "洞府";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var text = await players.FormatCaveAsync(context.Message.SenderWxId, cancellationToken);
        return CommandResult.Reply(text);
    }
}
