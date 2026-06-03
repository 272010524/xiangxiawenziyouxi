using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Conquest;
using Xiuxian.Game.Core.Conquest;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class ConquestBeastHomeHandler(IConquestBeastService beast) : ICommandHandler
{
    public string Name => "召唤兽";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await beast.ShowHomeAsync(ctx.Message.SenderWxId, ct));
}

public sealed class ConquestBeastBattleStatusHandler(IConquestBeastService beast) : ICommandHandler
{
    public string Name => "召唤兽战斗";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await beast.ShowBattleStatusAsync(ctx.Message.SenderWxId, ct));
}

public sealed class ConquestSummonHandler(IConquestBeastService beast) : ICommandHandler
{
    public string Name => "征伐召唤";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await beast.BattleViaSummonAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class GmConquestBeastHandler(XiuxianDbContext db, ConquestBeastGmOps gm) : ICommandHandler
{
    public string Name => "GM召唤兽";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var deny = await GmGuard.RequireGmAsync(db, ctx, ct);
        if (deny is not null) return deny;
        if (ctx.Args.Count < 2)
            return CommandResult.Reply("格式：GM召唤兽#玩家#开启|完成|清空");
        var (ok, reply) = ctx.Args[1] switch
        {
            "开启" => await gm.StartAsync(ctx.Message.SenderWxId, ctx.Args[0], ct),
            "完成" => await gm.CompleteAsync(ctx.Message.SenderWxId, ctx.Args[0], ct),
            "清空" => await gm.ClearAsync(ctx.Message.SenderWxId, ctx.Args[0], ct),
            _ => (false, "❌动作须为：开启/完成/清空")
        };
        return CommandResult.Reply(reply);
    }
}
