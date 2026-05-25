using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Guild;
using Xiuxian.Game.Abstractions.Pvp;
using Xiuxian.Game.Abstractions.Shop;
using Xiuxian.Game.Abstractions.Tokens;
using Xiuxian.Game.Core.Guild;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class ShopListHandler(IShopService shop) : ICommandHandler
{
    public string Name => "商城列表";
    public IEnumerable<string> Aliases => ["商城"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (context.Args.Count > 0)
            return CommandResult.Reply(await shop.ShowPageAsync(context.Args[0], ct));
        return CommandResult.Reply(await shop.ListPagesAsync(ct));
    }
}

public sealed class WanxianShopHandler(IShopService shop) : ICommandHandler
{
    public string Name => "万仙商城";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await shop.ShowWanxianAsync(ct));
}

public sealed class BuyItemHandler(IShopService shop) : ICommandHandler
{
    public string Name => "购买";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (context.Args.Count < 1)
            return CommandResult.Reply("用法：【购买#物品key#数量】默认万仙页");
        var pageKey = "wanxian";
        var itemKey = context.Args[0];
        var count = 1;
        if (context.Args.Count >= 2 && int.TryParse(context.Args[1], out var n))
            count = n;
        else if (context.Args.Count >= 2)
        {
            pageKey = context.Args[0];
            itemKey = context.Args[1];
            if (context.Args.Count >= 3 && int.TryParse(context.Args[2], out var n2))
                count = n2;
        }

        var (ok, reply) = await shop.BuyAsync(context.Message.SenderWxId, pageKey, itemKey, count, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ExchangeSpiritCrystalHandler(IShopService shop) : ICommandHandler
{
    public string Name => "兑换灵晶";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!long.TryParse(context.Args.FirstOrDefault(), out var amount) || amount <= 0)
            return CommandResult.Reply("用法：【兑换灵晶#数量】");
        var (ok, reply) = await shop.ExchangeAsync(context.Message.SenderWxId, "灵晶", amount, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ExchangeSpiritStoneHandler(IShopService shop) : ICommandHandler
{
    public string Name => "兑换灵石";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!long.TryParse(context.Args.FirstOrDefault(), out var amount) || amount <= 0)
            return CommandResult.Reply("用法：【兑换灵石#灵晶数量】");
        var (ok, reply) = await shop.ExchangeAsync(context.Message.SenderWxId, "灵石", amount, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ShikongTokenHandler(ITokenService tokens) : ICommandHandler
{
    public string Name => "时空令";
    public IEnumerable<string> Aliases => ["使用时空令"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await tokens.UseShikongTokenAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class MarchChainStartHandler(ITokenService tokens) : ICommandHandler
{
    public string Name => "行军令";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await tokens.StartMarchChainAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class MarchChainStopHandler(ITokenService tokens) : ICommandHandler
{
    public string Name => "关闭行军";
    public IEnumerable<string> Aliases => ["止行军"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await tokens.StopMarchChainAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class WildernessPkHandler(IPvpService pvp) : ICommandHandler
{
    public string Name => "野外PK";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!long.TryParse(context.Args.FirstOrDefault(), out var uid))
            return CommandResult.Reply("用法：【野外PK#对方UID】");
        var (ok, reply) = await pvp.WildernessPkAsync(context.Message.SenderWxId, uid, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class DuelChallengeHandler(IDuelService duel) : ICommandHandler
{
    public string Name => "决斗";
    public IEnumerable<string> Aliases => ["挑战决斗"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!long.TryParse(context.Args.FirstOrDefault(), out var uid))
            return CommandResult.Reply("用法：【决斗#对方UID】");
        var (ok, reply) = await duel.ChallengeAsync(context.Message.SenderWxId, uid, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class DuelAcceptHandler(IDuelService duel) : ICommandHandler
{
    public string Name => "同意决斗";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await duel.AcceptAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class DuelAttackHandler(IDuelService duel) : ICommandHandler
{
    public string Name => "决斗攻击";
    public IEnumerable<string> Aliases => ["决斗出招"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await duel.AttackAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class DuelForfeitHandler(IDuelService duel) : ICommandHandler
{
    public string Name => "认输";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await duel.ForfeitAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class GuildWarMenuHandler(IGuildWarService war) : ICommandHandler
{
    public string Name => "仙盟战";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await war.ShowWarMenuAsync(context.Message.SenderWxId, ct));
}

public sealed class GuildWarDeclareHandler(IGuildWarService war) : ICommandHandler
{
    public string Name => "宣战";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await war.RegisterWarAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}
