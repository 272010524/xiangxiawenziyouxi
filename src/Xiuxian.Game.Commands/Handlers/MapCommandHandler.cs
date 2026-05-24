using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Players;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class MapCommandHandler(IPlayerService players) : ICommandHandler
{
    public string Name => "地图";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var page = 1;
        if (context.Args.Count > 0 && int.TryParse(context.Args[0], out var p))
            page = p;

        var text = await players.FormatMapListAsync(context.Message.SenderWxId, page, cancellationToken);
        return CommandResult.Reply(text);
    }
}
