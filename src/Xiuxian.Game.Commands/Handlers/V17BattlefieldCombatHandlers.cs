using Xiuxian.Game.Abstractions.Battlefield;
using Xiuxian.Game.Abstractions.Commands;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class MoveBattlefieldHandler(IBattlefieldCombatService combat) : ICommandHandler
{
    public string Name => "移动战场";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await combat.MoveBattlefieldAsync(ctx.Message.SenderWxId, ctx.Message.ChatId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class BattlefieldReviveHandler(IBattlefieldCombatService combat) : ICommandHandler
{
    public string Name => "复活";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await combat.ReviveAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class BattlefieldBasicAttackHandler(IBattlefieldCombatService combat) : ICommandHandler
{
    public string Name => "A";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        await DispatchAsync(ctx, ct);
    private async Task<CommandResult> DispatchAsync(CommandContext ctx, CancellationToken ct)
    {
        var (handled, reply) = await combat.TryHandleCombatInputAsync(ctx.Message.SenderWxId, "A", ct);
        return handled ? CommandResult.Reply(reply ?? "") : CommandResult.NotHandled();
    }
}
