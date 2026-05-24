using Xiuxian.Game.Abstractions.Cave;
using Xiuxian.Game.Abstractions.Commands;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class CaveCommandHandler(ICaveService cave) : ICommandHandler
{
    public string Name => "洞府";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken) =>
        CommandResult.Reply(await cave.ShowCaveAsync(context.Message.SenderWxId, cancellationToken));
}
