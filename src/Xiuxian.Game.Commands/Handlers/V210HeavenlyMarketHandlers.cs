using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Guild;
using Xiuxian.Game.Abstractions.Trade;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class HeavenlyCourtMenuHandler(IHeavenlyCourtWarService court) : ICommandHandler
{
    public string Name => "天庭战";
    public IEnumerable<string> Aliases => ["天庭", "天庭战场"];
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await court.ShowMenuAsync(ctx.Message.SenderWxId, ct));
}

public sealed class RegisterHeavenlyCourtHandler(IHeavenlyCourtWarService court) : ICommandHandler
{
    public string Name => "报名天庭战";
    public IEnumerable<string> Aliases => ["战争号角", "购买战争号角"];
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await court.RegisterAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class EnterHeavenlyCourtHandler(IHeavenlyCourtWarService court) : ICommandHandler
{
    public string Name => "攻占天庭";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await court.EnterBattleAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class HeavenlyAttackPlayerHandler(IHeavenlyCourtWarService court) : ICommandHandler
{
    public string Name => "天庭攻击";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        if (!long.TryParse(ctx.Args.FirstOrDefault(), out var uid))
            return CommandResult.Reply("用法：【天庭攻击#UID】");
        var (ok, reply) = await court.AttackPlayerAsync(ctx.Message.SenderWxId, uid, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class HeavenlyDamageBoardHandler(IHeavenlyCourtWarService court) : ICommandHandler
{
    public string Name => "天庭战榜";
    public IEnumerable<string> Aliases => ["天庭伤害榜"];
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await court.ShowDamageBoardAsync(ctx.Message.SenderWxId, ct));
}

public sealed class TradeMarketHelpHandler(ITradeMarketService market) : ICommandHandler
{
    public string Name => "交易市场";
    public IEnumerable<string> Aliases => ["挂单市场", "市场"];
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await market.ShowMarketHelpAsync(ct));
}

public sealed class MarketListHandler(ITradeMarketService market) : ICommandHandler
{
    public string Name => "市场列表";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var page = ctx.Args.Count > 0 && int.TryParse(ctx.Args[0], out var p) ? p : 1;
        var filter = ctx.Args.Count > 1 ? ctx.Args[1] : null;
        return CommandResult.Reply(await market.ListMarketAsync(page, filter, ct));
    }
}

public sealed class PostSellOrderHandler(ITradeMarketService market) : ICommandHandler
{
    public string Name => "挂单出售";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        if (ctx.Args.Count < 3 || !int.TryParse(ctx.Args[1], out var qty) || !long.TryParse(ctx.Args[2], out var price))
            return CommandResult.Reply("用法：【挂单出售#物品key#数量#总价灵石】");
        var (ok, reply) = await market.PostSellOrderAsync(ctx.Message.SenderWxId, ctx.Args[0], qty, price, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class PostBuyOrderHandler(ITradeMarketService market) : ICommandHandler
{
    public string Name => "挂单收购";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        if (ctx.Args.Count < 3 || !int.TryParse(ctx.Args[1], out var qty) || !long.TryParse(ctx.Args[2], out var price))
            return CommandResult.Reply("用法：【挂单收购#物品key#数量#总价灵石】");
        var (ok, reply) = await market.PostBuyOrderAsync(ctx.Message.SenderWxId, ctx.Args[0], qty, price, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class BuyMarketOrderHandler(ITradeMarketService market) : ICommandHandler
{
    public string Name => "购买挂单";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        if (!long.TryParse(ctx.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【购买挂单#编号#数量】");
        var qty = ctx.Args.Count > 1 && int.TryParse(ctx.Args[1], out var q) ? q : 1;
        var (ok, reply) = await market.BuyOrderAsync(ctx.Message.SenderWxId, id, qty, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class MyMarketOrdersHandler(ITradeMarketService market) : ICommandHandler
{
    public string Name => "我的挂单";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await market.ListMyOrdersAsync(ctx.Message.SenderWxId, ct));
}

public sealed class CancelMarketOrderHandler(ITradeMarketService market) : ICommandHandler
{
    public string Name => "撤销挂单";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        if (!long.TryParse(ctx.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【撤销挂单#编号】");
        var (ok, reply) = await market.CancelOrderAsync(ctx.Message.SenderWxId, id, ct);
        return CommandResult.Reply(reply);
    }
}
