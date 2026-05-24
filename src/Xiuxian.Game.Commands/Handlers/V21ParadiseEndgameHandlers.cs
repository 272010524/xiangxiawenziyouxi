using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Endgame;
using Xiuxian.Game.Abstractions.Paradise;
using Xiuxian.Game.Abstractions.RunRing;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class ParadiseMenuHandler(IParadiseService paradise) : ICommandHandler
{
    public string Name => "数字乐园";
    public IEnumerable<string> Aliases => ["乐园列表"];

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await paradise.ShowParadiseAsync(context.Message.SenderWxId, ct));
}

public sealed class ParadiseDiceHandler(IParadiseService paradise) : ICommandHandler
{
    public string Name => "乐园骰子";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (context.Args.Count < 2 || !long.TryParse(context.Args[1], out var bet))
            return CommandResult.Reply("用法：【乐园骰子#大#1000】或【乐园骰子#小#灵石数】");
        var (ok, reply) = await paradise.PlayDiceAsync(context.Message.SenderWxId, context.Args[0], bet, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ParadiseRedPacketHandler(IParadiseService paradise) : ICommandHandler
{
    public string Name => "乐园红包";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (context.Args.Count < 2 || !long.TryParse(context.Args[1], out var bet))
            return CommandResult.Reply("用法：【乐园红包#单#1000】或【乐园红包#双#灵石数】");
        var (ok, reply) = await paradise.PlayRedPacketAsync(context.Message.SenderWxId, context.Args[0], bet, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class AscensionMenuHandler(IEndgameService endgame) : ICommandHandler
{
    public string Name => "飞升境界";
    public IEnumerable<string> Aliases => ["境界"];

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await endgame.ShowAscensionAsync(context.Message.SenderWxId, ct));
}

public sealed class ChaosBreakthroughHandler(IEndgameService endgame) : ICommandHandler
{
    public string Name => "混沌突破";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await endgame.BreakthroughAsync(context.Message.SenderWxId, "chaos", ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class LordAscensionHandler(IEndgameService endgame) : ICommandHandler
{
    public string Name => "宙主飞升";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await endgame.BreakthroughAsync(context.Message.SenderWxId, "lord", ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ChooseDaoPathHandler(IEndgameService endgame) : ICommandHandler
{
    public string Name => "选择道途";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var label = context.Args.FirstOrDefault();
        if (string.IsNullOrEmpty(label))
            return CommandResult.Reply("用法：【选择道途#创世】或【选择道途#灭世】");
        var (ok, reply) = await endgame.ChoosePathAsync(context.Message.SenderWxId, label, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class FinalAscensionHandler(IEndgameService endgame) : ICommandHandler
{
    public string Name => "终局突破";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await endgame.BreakthroughAsync(context.Message.SenderWxId, "final", ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class SkipRunRingHandler(IRunRingService runRing) : ICommandHandler
{
    public string Name => "跳过跑环";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await runRing.SkipRunRingAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}
