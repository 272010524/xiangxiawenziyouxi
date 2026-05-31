using Xiuxian.Game.Abstractions.Battlefield;
using Xiuxian.Game.Abstractions.Commands;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class BattlefieldMenuHandler(IBattlefieldService bf) : ICommandHandler
{
    public string Name => "战场";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await bf.ShowBattlefieldAsync(ctx.Message.SenderWxId, ct));
}

public sealed class BattlefieldRulesHandler(IBattlefieldService bf) : ICommandHandler
{
    public string Name => "战场规则";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await bf.ShowRulesAsync(ct));
}

public sealed class BattlefieldCommandsHelpHandler(IBattlefieldService bf) : ICommandHandler
{
    public string Name => "战场指令";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await bf.ShowCommandsAsync(ct));
}

public sealed class BattlefieldRecordsHandler(IBattlefieldService bf) : ICommandHandler
{
    public string Name => "战场记录";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await bf.ShowRecordsAsync(ctx.Message.SenderWxId, ct));
}

public sealed class ClaimBattlefieldWeeklyHandler(IBattlefieldService bf) : ICommandHandler
{
    public string Name => "领取战场周奖励";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await bf.ClaimWeeklyRewardAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ClaimBattlefieldSeasonHandler(IBattlefieldService bf) : ICommandHandler
{
    public string Name => "领取战场赛季奖励";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await bf.ClaimSeasonRewardAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ClaimBattlefieldCompensationHandler(IBattlefieldService bf) : ICommandHandler
{
    public string Name => "领取战场补偿";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await bf.ClaimCompensationAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class MeritShopHandler(IBattlefieldService bf) : ICommandHandler
{
    public string Name => "战功阁";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await bf.ShowMeritShopAsync(ctx.Message.SenderWxId, ct));
}

public sealed class MeritExchangeHandler(IBattlefieldService bf) : ICommandHandler
{
    public string Name => "战功兑换";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        if (!int.TryParse(ctx.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("❌指令错误");
        var (ok, reply) = await bf.ExchangeMeritAsync(ctx.Message.SenderWxId, id, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ClearBattlefieldAfkHandler(IBattlefieldService bf) : ICommandHandler
{
    public string Name => "消除挂机惩罚";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await bf.ClearAfkPenaltyAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}
