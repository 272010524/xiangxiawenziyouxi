using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.ExpeditionDungeons;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class ExpeditionDungeonListHandler(IExpeditionDungeonService svc) : ICommandHandler
{
    public string Name => "征伐副本";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await svc.ListAsync(context.Message.SenderWxId, hard: false, ct));
}

public sealed class HardExpeditionDungeonListHandler(IExpeditionDungeonService svc) : ICommandHandler
{
    public string Name => "困难征伐副本";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await svc.ListAsync(context.Message.SenderWxId, hard: true, ct));
}

public sealed class CreateExpeditionDungeonPartyHandler(IExpeditionDungeonService svc) : ICommandHandler
{
    public string Name => "创建征伐副本";
    public IEnumerable<string> Aliases => ["创建征伐队伍"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【创建征伐副本#编号】");
        var (_, reply) = await svc.CreatePartyAsync(context.Message.SenderWxId, id, hard: false, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class CreateHardExpeditionDungeonPartyHandler(IExpeditionDungeonService svc) : ICommandHandler
{
    public string Name => "创建困难征伐队伍";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【创建困难征伐队伍#编号】");
        var (_, reply) = await svc.CreatePartyAsync(context.Message.SenderWxId, id, hard: true, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class EnterExpeditionDungeonHandler(IExpeditionDungeonService svc) : ICommandHandler
{
    public string Name => "进入征伐副本";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【进入征伐副本#编号】");
        var (_, reply) = await svc.EnterAsync(context.Message.SenderWxId, id, hard: false, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class EnterHardExpeditionDungeonHandler(IExpeditionDungeonService svc) : ICommandHandler
{
    public string Name => "进入困难征伐副本";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【进入困难征伐副本#编号】");
        var (_, reply) = await svc.EnterAsync(context.Message.SenderWxId, id, hard: true, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class DisbandExpeditionDungeonHandler(IExpeditionDungeonService svc) : ICommandHandler
{
    public string Name => "解散征伐副本";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (_, reply) = await svc.DisbandAsync(context.Message.SenderWxId, hard: false, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class DisbandHardExpeditionDungeonHandler(IExpeditionDungeonService svc) : ICommandHandler
{
    public string Name => "解散困难征伐副本";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (_, reply) = await svc.DisbandAsync(context.Message.SenderWxId, hard: true, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class BuyExpeditionDungeonRunHandler(IExpeditionDungeonService svc) : ICommandHandler
{
    public string Name => "兑换征伐副本次数";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (_, reply) = await svc.BuyWeeklyRunAsync(context.Message.SenderWxId, hard: false, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class BuyHardExpeditionDungeonRunHandler(IExpeditionDungeonService svc) : ICommandHandler
{
    public string Name => "兑换困难征伐次数";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (_, reply) = await svc.BuyWeeklyRunAsync(context.Message.SenderWxId, hard: true, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ExpeditionDungeonFightHandler(IExpeditionDungeonService svc) : ICommandHandler
{
    public string Name => "征伐副本挑战";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (_, reply) = await svc.FightRoundAsync(context.Message.SenderWxId, hard: false, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class HardExpeditionDungeonFightHandler(IExpeditionDungeonService svc) : ICommandHandler
{
    public string Name => "困难征伐副本挑战";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (_, reply) = await svc.FightRoundAsync(context.Message.SenderWxId, hard: true, ct);
        return CommandResult.Reply(reply);
    }
}
