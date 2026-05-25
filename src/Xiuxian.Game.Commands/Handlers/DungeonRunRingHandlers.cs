using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Dungeons;
using Xiuxian.Game.Abstractions.RunRing;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class DungeonListHandler(IDungeonService dungeon) : ICommandHandler
{
    public string Name => "副本";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken) =>
        CommandResult.Reply(await dungeon.ListDungeonsAsync(context.Message.SenderWxId, cancellationToken));
}

public sealed class EnterDungeonHandler(IDungeonService dungeon) : ICommandHandler
{
    public string Name => "进入副本";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【进入副本#编号】");
        var (ok, reply) = await dungeon.EnterDungeonAsync(context.Message.SenderWxId, id, cancellationToken);
        return CommandResult.Reply(reply ?? "");
    }
}

public sealed class ClaimDungeonHandler(IDungeonService dungeon) : ICommandHandler
{
    public string Name => "领取副本";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var (ok, reply) = await dungeon.ClaimDungeonAsync(context.Message.SenderWxId, cancellationToken);
        return CommandResult.Reply(reply ?? "");
    }
}

public sealed class RunRingHandler(IRunRingService runRing) : ICommandHandler
{
    public string Name => "跑环";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken) =>
        CommandResult.Reply(await runRing.ShowRunRingAsync(context.Message.SenderWxId, cancellationToken));
}

public sealed class SubmitEquipmentRunRingHandler(IRunRingService runRing) : ICommandHandler
{
    public string Name => "提交装备";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var bagId))
            return CommandResult.Reply("用法：【提交装备#背包编号】（跑环征伐装备任务时）");
        var (ok, reply) = await runRing.SubmitEquipmentForRunRingAsync(context.Message.SenderWxId, bagId, cancellationToken);
        return CommandResult.Reply(reply ?? "");
    }
}

public sealed class SubmitRunRingHandler(IRunRingService runRing) : ICommandHandler
{
    public string Name => "提交跑环";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var (ok, reply) = await runRing.SubmitRunRingAsync(context.Message.SenderWxId, cancellationToken);
        return CommandResult.Reply(reply ?? "");
    }
}

public sealed class RunRingResetHandler(IRunRingService runRing) : ICommandHandler
{
    public string Name => "跑环重置";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var (ok, reply) = await runRing.ResetRunRingAsync(context.Message.SenderWxId, cancellationToken);
        return CommandResult.Reply(reply ?? "");
    }
}
