using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Battlefield;
using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Kunlun;
using Xiuxian.Game.Core.Kunlun.Trial;
using Xiuxian.Infrastructure.Data;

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

public sealed class BattlefieldBasicAttackHandler(
    XiuxianDbContext db,
    IKunlunTrialCombatService trialCombat,
    IBattlefieldCombatService combat) : ICommandHandler
{
    public string Name => "A";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var wx = ctx.Message.SenderWxId;
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wx, ct);
        if (p is not null)
        {
            var ambiguous = KunlunTrialActivityGuard.CheckAmbiguousDualActivity(p);
            if (ambiguous.Blocked)
                return CommandResult.Reply(ambiguous.Message);
        }
        var (tHandled, tReply) = await trialCombat.TryHandleCombatInputAsync(wx, "A", ct);
        if (tHandled) return CommandResult.Reply(tReply ?? "");
        var (handled, reply) = await combat.TryHandleCombatInputAsync(wx, "A", ct);
        return handled ? CommandResult.Reply(reply ?? "") : CommandResult.NotHandled();
    }
}
