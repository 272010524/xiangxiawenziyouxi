using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Players;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class LevelUpCommandHandler(IPlayerService players) : ICommandHandler
{
    public string Name => "升级";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var (_, reply) = await players.TryLevelUpAsync(context.Message.SenderWxId, cancellationToken);
        return CommandResult.Reply(reply ?? "升级失败");
    }
}
