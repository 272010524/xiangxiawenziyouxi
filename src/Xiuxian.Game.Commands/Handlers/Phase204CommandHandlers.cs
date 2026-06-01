using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Equipment;
using Xiuxian.Game.Abstractions.Gm;
using Xiuxian.Game.Abstractions.Tianji;
using Xiuxian.Game.Content;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class TianjiShopMenuHandler(ITianjiShopService shop) : ICommandHandler
{
    public string Name => "天机阁";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken) =>
        CommandResult.Reply(await shop.FormatMenuAsync(context.Message.SenderWxId, cancellationToken));
}

public sealed class TianjiExchangeCommandHandler(ITianjiShopService shop) : ICommandHandler
{
    public string Name => "天机兑换";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【天机兑换#编号】或【天机兑换#编号#数量】");
        var count = 1;
        if (context.Args.Count >= 2 && int.TryParse(context.Args[1], out var n) && n > 0) count = n;
        var (_, reply) = await shop.ExchangeAsync(context.Message.SenderWxId, id, count, cancellationToken);
        return CommandResult.Reply(reply);
    }
}

public sealed class GmTianjiPointsCommandHandler(XiuxianDbContext db, IGmOpsService gm) : ICommandHandler
{
    public string Name => "GM天机";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        if (context.Args.Count < 3) return CommandResult.Reply("用法：【GM天机#玩家#增加#数量】");
        if (!int.TryParse(context.Args[2], out var amount)) return CommandResult.Reply("数量无效");
        var (_, reply) = await gm.AdjustTianjiPointsAsync(context.Message.SenderWxId, context.Args[0], context.Args[1], amount, cancellationToken);
        return CommandResult.Reply(reply);
    }
}

public sealed class GmAttributeCommandHandler(XiuxianDbContext db, IGmOpsService gm) : ICommandHandler
{
    public string Name => "GM属性";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        if (context.Args.Count < 4) return CommandResult.Reply("用法：【GM属性#玩家#生命#增加#100】");
        if (!long.TryParse(context.Args[3], out var val)) return CommandResult.Reply("数值无效");
        var (_, reply) = await gm.AdjustAttributeAsync(context.Message.SenderWxId, context.Args[0], context.Args[1], context.Args[2], val, cancellationToken);
        return CommandResult.Reply(reply);
    }
}

public sealed class GmCombatPowerCommandHandler(XiuxianDbContext db, IGmOpsService gm) : ICommandHandler
{
    public string Name => "GM战力";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        if (context.Args.Count < 3) return CommandResult.Reply("用法：【GM战力#玩家#增加#1000】");
        if (!long.TryParse(context.Args[2], out var val)) return CommandResult.Reply("数值无效");
        var (_, reply) = await gm.AdjustCombatPowerAsync(context.Message.SenderWxId, context.Args[0], context.Args[1], val, cancellationToken);
        return CommandResult.Reply(reply);
    }
}

public sealed class GmDungeonTokenCommandHandler(XiuxianDbContext db, IGmOpsService gm) : ICommandHandler
{
    public string Name => "GM副本令牌";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        if (context.Args.Count < 4) return CommandResult.Reply("用法：【GM副本令牌#玩家#普通副本#增加#1】");
        if (!int.TryParse(context.Args[3], out var val)) return CommandResult.Reply("数量无效");
        var (_, reply) = await gm.AdjustRunCountAsync(context.Message.SenderWxId, context.Args[0], context.Args[1], context.Args[2], val, cancellationToken);
        return CommandResult.Reply(reply);
    }
}

public sealed class GmRunCountCommandHandler(XiuxianDbContext db, IGmOpsService gm) : ICommandHandler
{
    public string Name => "GM次数";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        if (context.Args.Count >= 2 && context.Args[1] == "无限")
        {
            var (_, reply) = await gm.SetUnlimitedRunsAsync(context.Message.SenderWxId, context.Args[0], context.Args[0], true, cancellationToken);
            return CommandResult.Reply(reply);
        }
        if (context.Args.Count >= 2 && context.Args[1] == "取消无限")
        {
            var (_, reply) = await gm.SetUnlimitedRunsAsync(context.Message.SenderWxId, context.Args[0], null, false, cancellationToken);
            return CommandResult.Reply(reply);
        }
        if (context.Args.Count < 4) return CommandResult.Reply("用法：【GM次数#玩家#战场#增加#10】或【GM次数#玩家#普通副本#无限】");
        if (context.Args[2] == "无限")
        {
            var (_, reply) = await gm.SetUnlimitedRunsAsync(context.Message.SenderWxId, context.Args[0], context.Args[1], true, cancellationToken);
            return CommandResult.Reply(reply);
        }
        if (!int.TryParse(context.Args[3], out var val)) return CommandResult.Reply("数量无效");
        var (_, reply2) = await gm.AdjustRunCountAsync(context.Message.SenderWxId, context.Args[0], context.Args[1], context.Args[2], val, cancellationToken);
        return CommandResult.Reply(reply2);
    }
}

public sealed class GmGrantEquipmentCommandHandler(XiuxianDbContext db, INormalEquipmentForgeService equip) : ICommandHandler
{
    public string Name => "GM发装备";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        if (context.Args.Count < 4) return CommandResult.Reply("用法：【GM发装备#玩家#境界#评级#部位】");
        var (_, reply) = await equip.GmGrantEquipmentAsync(context.Message.SenderWxId, context.Args[0], context.Args[1], context.Args[2], context.Args[3], cancellationToken);
        return CommandResult.Reply(reply);
    }
}

public sealed class GmDeleteEquipmentCommandHandler(XiuxianDbContext db, INormalEquipmentForgeService equip) : ICommandHandler
{
    public string Name => "GM删装备";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        if (!int.TryParse(context.Args.ElementAtOrDefault(1), out var idx))
            return CommandResult.Reply("用法：【GM删装备#玩家#背包编号】");
        var (_, reply) = await equip.GmDeleteEquipmentAsync(context.Message.SenderWxId, context.Args[0], idx, cancellationToken);
        return CommandResult.Reply(reply);
    }
}

public sealed class GmClearEquipmentCommandHandler(XiuxianDbContext db, INormalEquipmentForgeService equip) : ICommandHandler
{
    public string Name => "GM清装备";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        var target = context.Args.FirstOrDefault() ?? "自己";
        var (_, reply) = await equip.GmClearEquipmentBagAsync(context.Message.SenderWxId, target, cancellationToken);
        return CommandResult.Reply(reply);
    }
}

public sealed class UnequipItemCommandHandler(INormalEquipmentForgeService equip) : ICommandHandler
{
    public string Name => "取下";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【取下#背包编号】");
        var (_, reply) = await equip.UnequipAsync(context.Message.SenderWxId, id, cancellationToken);
        return CommandResult.Reply(reply);
    }
}
