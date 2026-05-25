using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Social;
using Xiuxian.Game.Abstractions.Trade;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class TradeHelpHandler(IPlayerTradeService trade) : ICommandHandler
{
    public string Name => "交易";
    public IEnumerable<string> Aliases => ["玩家交易"];
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await trade.ShowTradeHelpAsync(ctx.Message.SenderWxId, ct));
}

public sealed class MyTradesHandler(IPlayerTradeService trade) : ICommandHandler
{
    public string Name => "我的交易";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await trade.ListMyTradesAsync(ctx.Message.SenderWxId, ct));
}

public sealed class CreateTradeHandler(IPlayerTradeService trade) : ICommandHandler
{
    public string Name => "发起交易";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        if (!long.TryParse(ctx.Args.FirstOrDefault(), out var uid))
            return CommandResult.Reply("用法：【发起交易#UID#灵石#数量】或【交易请求#UID#灵石#A#灵晶#B】");
        var offer = string.Join("#", ctx.Args.Skip(1));
        var (ok, reply) = await trade.CreateTradeAsync(ctx.Message.SenderWxId, uid, offer, null, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class TradeRequestHandler(IPlayerTradeService trade) : ICommandHandler
{
    public string Name => "交易请求";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        if (ctx.Args.Count < 3 || !long.TryParse(ctx.Args[0], out var uid))
            return CommandResult.Reply("用法：【交易请求#UID#灵石#5000#换#灵晶#10】");
        var swapIdx = -1;
        for (var i = 0; i < ctx.Args.Count; i++)
        {
            if (ctx.Args[i] is "换") { swapIdx = i; break; }
        }
        string offer;
        string? request = null;
        if (swapIdx < 0)
            offer = string.Join("#", ctx.Args.Skip(1));
        else
        {
            offer = string.Join("#", ctx.Args.Skip(1).Take(swapIdx - 1));
            request = string.Join("#", ctx.Args.Skip(swapIdx + 1));
        }
        var (ok, reply) = await trade.CreateTradeAsync(ctx.Message.SenderWxId, uid, offer, request, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class AcceptTradeHandler(IPlayerTradeService trade) : ICommandHandler
{
    public string Name => "接受交易";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        if (!long.TryParse(ctx.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【接受交易#编号】");
        var (ok, reply) = await trade.AcceptTradeAsync(ctx.Message.SenderWxId, id, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class CancelTradeHandler(IPlayerTradeService trade) : ICommandHandler
{
    public string Name => "取消交易";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        if (!long.TryParse(ctx.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【取消交易#编号】");
        var (ok, reply) = await trade.CancelTradeAsync(ctx.Message.SenderWxId, id, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class HireMercenaryMenuHandler(IHireMercenaryService hire) : ICommandHandler
{
    public string Name => "雇佣散修";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        if (ctx.Args.Count == 0)
            return CommandResult.Reply(await hire.ShowHireMenuAsync(ctx.Message.SenderWxId, ct));
        var (ok, reply) = await hire.ActivateMercenaryAsync(ctx.Message.SenderWxId, ctx.Args[0], ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ImageSignInStreakHandler(Xiuxian.Game.Abstractions.Daily.IImageSignInService signIn) : ICommandHandler
{
    public string Name => "图片签到记录";
    public IEnumerable<string> Aliases => ["连签"];
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await signIn.ShowStreakAsync(ctx.Message.SenderWxId, ct));
}
