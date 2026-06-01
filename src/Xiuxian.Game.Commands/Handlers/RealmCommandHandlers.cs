using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Players;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class RealmCommandHandler(IRealmAscensionService realm) : ICommandHandler
{
    public string Name => "境界";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var text = await realm.ShowRealmAsync(context.Message.SenderWxId, cancellationToken);
        return CommandResult.Reply(text);
    }
}

public sealed class AncestorRealmCommandHandler(IRealmAscensionService realm) : ICommandHandler
{
    public string Name => "祖神境界";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var label = context.Args.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(label))
            return CommandResult.Reply("用法：【祖神境界#创世祖神】或【祖神境界#灭世祖魔】");
        var (ok, reply) = await realm.ChooseAncestorAsync(context.Message.SenderWxId, label.Trim(), cancellationToken);
        return CommandResult.Reply(reply);
    }
}
