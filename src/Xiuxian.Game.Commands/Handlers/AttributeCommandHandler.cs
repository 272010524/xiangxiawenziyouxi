using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Players;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class AttributeCommandHandler(IPlayerService players) : ICommandHandler
{
    public string Name => "属性";
    public IEnumerable<string> Aliases => ["状态栏", "人物"];

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var text = await players.FormatAttributesAsync(context.Message.SenderWxId, cancellationToken);
        return CommandResult.Reply(text);
    }
}
