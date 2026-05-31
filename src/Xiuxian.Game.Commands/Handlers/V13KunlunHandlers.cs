using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Kunlun;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class KunlunDonateMenuHandler(IKunlunService kunlun) : ICommandHandler
{
    public string Name => "昆仑山捐献";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await kunlun.ShowDonateMenuAsync(context.Message.SenderWxId, ct));
}

public sealed class KunlunEquipmentPageHandler(IKunlunService kunlun) : KunlunCategoryPageHandlerBase(kunlun, "equipment", "昆仑山装备");
public sealed class KunlunHerbPageHandler(IKunlunService kunlun) : KunlunCategoryPageHandlerBase(kunlun, "herb", "昆仑山药材");
public sealed class KunlunOrePageHandler(IKunlunService kunlun) : KunlunCategoryPageHandlerBase(kunlun, "ore", "昆仑山矿石");
public sealed class KunlunPillPageHandler(IKunlunService kunlun) : KunlunCategoryPageHandlerBase(kunlun, "pill", "昆仑山丹药");

public abstract class KunlunCategoryPageHandlerBase(IKunlunService kunlun, string categoryKey, string commandName) : ICommandHandler
{
    public string Name => commandName;
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var page = context.Args.Count > 0 && int.TryParse(context.Args[0], out var p) ? p : 1;
        return CommandResult.Reply(await kunlun.ShowDonateCategoryAsync(context.Message.SenderWxId, categoryKey, page, ct));
    }
}

public sealed class DonateEquipmentHandler(IKunlunService kunlun) : ICommandHandler
{
    public string Name => "捐献装备";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var bag))
            return CommandResult.Reply("❌指令错误");
        var (ok, reply) = await kunlun.DonateEquipmentAsync(context.Message.SenderWxId, bag, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class BatchDonateEquipmentHandler(IKunlunService kunlun) : ICommandHandler
{
    public string Name => "一键捐献装备";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        string? realm = null;
        var sOnly = false;
        if (context.Args.Count == 1)
        {
            if (string.Equals(context.Args[0], "S", StringComparison.OrdinalIgnoreCase))
                sOnly = true;
            else
                realm = context.Args[0];
        }
        else if (context.Args.Count >= 2)
        {
            realm = context.Args[0];
            sOnly = string.Equals(context.Args[1], "S", StringComparison.OrdinalIgnoreCase);
        }
        var (ok, reply) = await kunlun.BatchDonateEquipmentAsync(context.Message.SenderWxId, realm, sOnly, ct);
        return CommandResult.Reply(reply);
    }
}

public abstract class DonateMaterialHandlerBase(IKunlunService kunlun, string categoryKey) : ICommandHandler
{
    public abstract string Name { get; }
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (context.Args.Count < 2 ||
            !int.TryParse(context.Args[0], out var listIndex) ||
            !int.TryParse(context.Args[1], out var count))
            return CommandResult.Reply("❌指令错误");
        var (_, reply) = await kunlun.DonateMaterialAsync(context.Message.SenderWxId, categoryKey, listIndex, count, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class DonateHerbHandler(IKunlunService kunlun) : DonateMaterialHandlerBase(kunlun, "herb")
{
    public override string Name => "捐献药材";
}

public sealed class BatchDonateHerbOneHandler(IKunlunService kunlun) : ICommandHandler
{
    public string Name => "一键捐献药材";
    public IEnumerable<string> Aliases => ["一键卷选药材"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (context.Args.Count == 0)
        {
            var (ok, reply) = await kunlun.BatchDonateMaterialAllAsync(context.Message.SenderWxId, "herb", ct);
            return CommandResult.Reply(reply);
        }
        if (!int.TryParse(context.Args[0], out var idx))
            return CommandResult.Reply("❌指令错误");
        var (ok2, reply2) = await kunlun.BatchDonateMaterialOneAsync(context.Message.SenderWxId, "herb", idx, ct);
        return CommandResult.Reply(reply2);
    }
}

public sealed class DonateOreHandler(IKunlunService kunlun) : DonateMaterialHandlerBase(kunlun, "ore")
{
    public override string Name => "捐献矿石";
}

public sealed class BatchDonateOreHandler(IKunlunService kunlun) : ICommandHandler
{
    public string Name => "一键捐献矿石";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (context.Args.Count == 0)
        {
            var (ok, reply) = await kunlun.BatchDonateMaterialAllAsync(context.Message.SenderWxId, "ore", ct);
            return CommandResult.Reply(reply);
        }
        if (!int.TryParse(context.Args[0], out var idx))
            return CommandResult.Reply("❌指令错误");
        var (ok2, reply2) = await kunlun.BatchDonateMaterialOneAsync(context.Message.SenderWxId, "ore", idx, ct);
        return CommandResult.Reply(reply2);
    }
}

public sealed class DonatePillHandler(IKunlunService kunlun) : DonateMaterialHandlerBase(kunlun, "pill")
{
    public override string Name => "捐献丹药";
}

public sealed class BatchDonatePillHandler(IKunlunService kunlun) : ICommandHandler
{
    public string Name => "一键捐献丹药";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (context.Args.Count == 0)
        {
            var (ok, reply) = await kunlun.BatchDonateMaterialAllAsync(context.Message.SenderWxId, "pill", ct);
            return CommandResult.Reply(reply);
        }
        if (!int.TryParse(context.Args[0], out var idx))
            return CommandResult.Reply("❌指令错误");
        var (ok2, reply2) = await kunlun.BatchDonateMaterialOneAsync(context.Message.SenderWxId, "pill", idx, ct);
        return CommandResult.Reply(reply2);
    }
}

public sealed class ClaimKunlunWeeklyHandler(IKunlunService kunlun) : ICommandHandler
{
    public string Name => "领取昆仑山";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await kunlun.ClaimWeeklyAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class UseKunlunReputationChestHandler(IKunlunService kunlun) : ICommandHandler
{
    public string Name => "使用昆仑山声望宝箱";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var count = context.Args.Count > 0 && int.TryParse(context.Args[0], out var c) ? c : 1;
        var (ok, reply) = await kunlun.UseReputationChestAsync(context.Message.SenderWxId, count, ct);
        return CommandResult.Reply(reply);
    }
}
