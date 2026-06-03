using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Core.Conquest;
using Xiuxian.Game.Core.Gm;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class GmAncestorSetHandler(XiuxianDbContext db, ConquestAncestorSetGmOps gm) : ICommandHandler
{
    public string Name => "GM祖神套装";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var deny = await GmGuard.RequireGmAsync(db, ctx, ct);
        if (deny is not null) return deny;
        if (ctx.Args.Count < 1)
            return CommandResult.Reply("格式：GM祖神套装#玩家#随机|武器|衣服|帽子|腰带|手镯|鞋子");
        var part = ctx.Args.Count > 1 ? ctx.Args[1] : "随机";
        var (ok, reply) = await gm.GrantAsync(ctx.Message.SenderWxId, ctx.Args[0], part, ct);
        return CommandResult.Reply(reply);
    }
}
