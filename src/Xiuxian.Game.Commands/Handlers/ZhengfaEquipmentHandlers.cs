using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Equipment;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class MyEquipmentHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "我的装备";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await eq.ShowMyEquipmentAsync(context.Message.SenderWxId, ct));
}

public sealed class EquipmentBagHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "装备背包";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var page = context.Args.Count > 0 && int.TryParse(context.Args[0], out var p) ? p : 1;
        return CommandResult.Reply(await eq.ShowEquipmentBagAsync(context.Message.SenderWxId, page, ct));
    }
}

public sealed class EquipmentGuideHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "装备指令";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await eq.ShowEquipmentGuideAsync(ct));
}

public sealed class EquipItemHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "装备";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【装备#背包编号】");
        var (ok, reply) = await eq.EquipFromBagAsync(context.Message.SenderWxId, id, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ZhengfaRefineHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "洗练";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply(await eq.ShowRefinePanelAsync(context.Message.SenderWxId, ct));
        var (ok, reply) = await eq.RefineByIndexAsync(context.Message.SenderWxId, id, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ZhengfaAffixMenuHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "附灵";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await eq.ShowAffixMenuAsync(context.Message.SenderWxId, ct));
}

public sealed class AffixWeaponHandler(IZhengfaEquipmentService eq) : AffixSlotHandlerBase(eq)
{
    public override string Name => "附灵武器";
    protected override string SlotKey => "武器";
}

public sealed class AffixHatHandler(IZhengfaEquipmentService eq) : AffixSlotHandlerBase(eq)
{
    public override string Name => "附灵帽子";
    protected override string SlotKey => "帽子";
}

public sealed class AffixClothesHandler(IZhengfaEquipmentService eq) : AffixSlotHandlerBase(eq)
{
    public override string Name => "附灵衣服";
    protected override string SlotKey => "衣服";
}

public sealed class AffixBraceletHandler(IZhengfaEquipmentService eq) : AffixSlotHandlerBase(eq)
{
    public override string Name => "附灵手镯";
    protected override string SlotKey => "手镯";
}

public sealed class AffixBeltHandler(IZhengfaEquipmentService eq) : AffixSlotHandlerBase(eq)
{
    public override string Name => "附灵腰带";
    protected override string SlotKey => "腰带";
}

public sealed class AffixShoesHandler(IZhengfaEquipmentService eq) : AffixSlotHandlerBase(eq)
{
    public override string Name => "附灵鞋子";
    protected override string SlotKey => "鞋子";
}

public abstract class AffixSlotHandlerBase(IZhengfaEquipmentService eq) : ICommandHandler
{
    public abstract string Name { get; }
    protected abstract string SlotKey { get; }

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var arg = context.Args.FirstOrDefault() ?? "1";
        string? label = null;
        var tier = 1;
        if (arg.Contains('仙', StringComparison.Ordinal)) label = "仙阶";
        else if (arg.Contains('神', StringComparison.Ordinal)) label = "神阶";
        else if (!int.TryParse(arg, out tier)) tier = 1;
        var (ok, reply) = await eq.AffixEquipAsync(context.Message.SenderWxId, SlotKey, tier, label, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class WashAliasHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "洗炼";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【洗炼#背包编号】");
        var (ok, reply) = await eq.RefineByIndexAsync(context.Message.SenderWxId, id, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class TransferMenuHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "移灵";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await eq.ShowTransferMenuAsync(context.Message.SenderWxId, ct));
}

public sealed class PutTransferSourceHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "放入移灵";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【放入移灵#背包编号】");
        var (ok, reply) = await eq.TransferPutSourceAsync(context.Message.SenderWxId, id, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class PutTransferTargetHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "放入附灵";
    public IEnumerable<string> Aliases => ["放入附灵装备"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【放入附灵#背包编号】");
        var (ok, reply) = await eq.TransferPutTargetAsync(context.Message.SenderWxId, id, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ClearTransferHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "清空移灵";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await eq.TransferClearAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ExecuteTransferHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "开始移灵";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await eq.TransferExecuteAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class BulkSmeltHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "一键熔炼";
    public IEnumerable<string> Aliases => ["一件熔炼"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var realm = context.Args.FirstOrDefault();
        var (ok, reply) = await eq.BulkSmeltAsync(context.Message.SenderWxId, realm, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class MergeAffixHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "融合附灵";
    public IEnumerable<string> Aliases => ["一键融合附灵"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var tier = int.TryParse(context.Args.FirstOrDefault(), out var t) ? t : 1;
        var (ok, reply) = await eq.MergeAffixAsync(context.Message.SenderWxId, tier, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class SmeltEquipmentHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "熔炼";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【熔炼#背包编号】");
        var (ok, reply) = await eq.SmeltAsync(context.Message.SenderWxId, id, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class EnableRefineHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "开启洗练";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await eq.ToggleRefineAsync(context.Message.SenderWxId, true, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class DisableRefineHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "关闭洗练";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await eq.ToggleRefineAsync(context.Message.SenderWxId, false, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class EnableAffixHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "开启附灵";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await eq.ToggleAffixAsync(context.Message.SenderWxId, true, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class DisableAffixHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "关闭附灵";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await eq.ToggleAffixAsync(context.Message.SenderWxId, false, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class EquipmentRefinePanelHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "装备精炼";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await eq.ShowRefinePanelAsync(context.Message.SenderWxId, ct));
}

public sealed class OreShopHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "矿石商城";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await eq.ShowOreShopAsync(ct));
}

public sealed class BuyOreHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "购买矿石";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【购买矿石#编号#数量】");
        var count = context.Args.Count > 1 && int.TryParse(context.Args[1], out var c) ? c : 1;
        var (ok, reply) = await eq.BuyOreAsync(context.Message.SenderWxId, id, count, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class SetReforgeRandomHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "套装重铸";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【套装重铸#背包编号】（须已穿戴 SSS+ 套装仙器）");
        var (ok, reply) = await eq.ReforgeSetRandomAsync(context.Message.SenderWxId, id, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class SetReforgeTargetedHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "指定套装重铸";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (context.Args.Count < 2
            || !int.TryParse(context.Args[0], out var id))
            return CommandResult.Reply("用法：【指定套装重铸#编号#套装名】如【指定套装重铸#1#暴君】");
        var (ok, reply) = await eq.ReforgeSetTargetedAsync(
            context.Message.SenderWxId, id, context.Args[1], ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class SecretRealmHandler(IZhengfaEquipmentService eq) : ICommandHandler
{
    public string Name => "秘境";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var mapId = int.TryParse(context.Args.FirstOrDefault(), out var m) ? m : 0;
        var (ok, reply) = await eq.ExploreSecretRealmAsync(context.Message.SenderWxId, mapId, ct);
        return CommandResult.Reply(reply);
    }
}
