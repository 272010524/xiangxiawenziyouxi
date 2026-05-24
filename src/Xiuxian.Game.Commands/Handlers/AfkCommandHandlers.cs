using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Players;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class LianliCommandHandler(IPlayerService players) : ICommandHandler
{
    public string Name => "历练";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var (_, reply) = await players.StartAfkAsync(context.Message.SenderWxId, "历练", null, cancellationToken);
        return CommandResult.Reply(reply ?? "失败");
    }
}

public sealed class EndLianliCommandHandler(IPlayerService players) : ICommandHandler
{
    public string Name => "结束历练";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var (_, reply) = await players.EndAfkAsync(context.Message.SenderWxId, cancellationToken);
        return CommandResult.Reply(reply ?? "失败");
    }
}

public sealed class DazuoCommandHandler(IPlayerService players) : ICommandHandler
{
    public string Name => "打坐";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var (_, reply) = await players.StartAfkAsync(context.Message.SenderWxId, "打坐", null, cancellationToken);
        return CommandResult.Reply(reply ?? "失败");
    }
}

public sealed class EndDazuoCommandHandler(IPlayerService players) : ICommandHandler
{
    public string Name => "结束打坐";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var (_, reply) = await players.EndAfkAsync(context.Message.SenderWxId, cancellationToken);
        return CommandResult.Reply(reply ?? "失败");
    }
}

public sealed class StatusCommandHandler(IPlayerService players) : ICommandHandler
{
    public string Name => "状态";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var text = await players.FormatStatusAsync(context.Message.SenderWxId, cancellationToken);
        return CommandResult.Reply(text);
    }
}
