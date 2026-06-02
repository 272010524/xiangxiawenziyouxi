using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Gm;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class GmLevelUpCommandHandler(XiuxianDbContext db, IGmOpsService gm) : ICommandHandler
{
    public string Name => "GM升级";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        if (context.Args.Count < 1)
            return CommandResult.Reply("用法：【GM升级#玩家】或【GM升级#玩家#次数】或【GM升级#玩家#次数#创世祖神】");

        var target = context.Args[0];
        var count = 1;
        string? branch = null;
        if (context.Args.Count >= 2 && int.TryParse(context.Args[1], out var n) && n > 0)
        {
            count = n;
            if (context.Args.Count >= 3) branch = context.Args[2];
        }
        else if (context.Args.Count >= 2)
            branch = context.Args[1];

        var (_, reply) = await gm.GmLevelUpAsync(context.Message.SenderWxId, target, count, branch, cancellationToken);
        return CommandResult.Reply(reply);
    }
}

public sealed class GmBattlefieldRankCommandHandler(XiuxianDbContext db, IGmOpsService gm) : ICommandHandler
{
    public string Name => "GM战场段位";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        if (context.Args.Count < 2)
            return CommandResult.Reply("用法：【GM战场段位#玩家#段位】或【GM战场段位#玩家#段位#阶#星】");

        var target = context.Args[0];
        var rank = context.Args[1];
        int? stage = null;
        int? stars = null;
        if (context.Args.Count >= 3 && int.TryParse(context.Args[2], out var st)) stage = st;
        if (context.Args.Count >= 4 && int.TryParse(context.Args[3], out var sr)) stars = sr;

        var (_, reply) = await gm.SetBattlefieldRankAsync(
            context.Message.SenderWxId, target, rank, stage, stars, cancellationToken);
        return CommandResult.Reply(reply);
    }
}

public sealed class GmBattlefieldRewardCommandHandler(XiuxianDbContext db, IGmOpsService gm) : ICommandHandler
{
    public string Name => "GM战场奖励";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        if (context.Args.Count < 3)
            return CommandResult.Reply("用法：【GM战场奖励#玩家#周奖励#无限】等");

        var (_, reply) = await gm.ConfigureBattlefieldRewardTestAsync(
            context.Message.SenderWxId, context.Args[0], context.Args[1], context.Args[2], cancellationToken);
        return CommandResult.Reply(reply);
    }
}
