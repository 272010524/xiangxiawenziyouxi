using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Equipment;
using Xiuxian.Game.Abstractions.LifeSkills;
using Xiuxian.Game.Content;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class LifeSkillsCommandHandler(ILifeSkillService life) : ICommandHandler
{
    public string Name => "生活技能";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken) =>
        CommandResult.Reply(await life.FormatLifeSkillsAsync(context.Message.SenderWxId, cancellationToken));
}

public sealed class MiningAreasCommandHandler(ILifeSkillService life) : ICommandHandler
{
    public string Name => "挖矿区域";
    public IEnumerable<string> Aliases => ["采矿区域", "矿区"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken) =>
        CommandResult.Reply(await life.FormatMiningAreasAsync(context.Message.SenderWxId, cancellationToken));
}

public sealed class HerbAreasCommandHandler(ILifeSkillService life) : ICommandHandler
{
    public string Name => "采药区域";
    public IEnumerable<string> Aliases => ["药区"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken) =>
        CommandResult.Reply(await life.FormatHerbAreasAsync(context.Message.SenderWxId, cancellationToken));
}

public sealed class MoveMineCommandHandler(ILifeSkillService life) : ICommandHandler
{
    public string Name => "移动挖矿";
    public IEnumerable<string> Aliases => ["移动采矿"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【移动挖矿#编号】");
        var (_, reply) = await life.MoveMineAreaAsync(context.Message.SenderWxId, id, cancellationToken);
        return CommandResult.Reply(reply);
    }
}

public sealed class MoveHerbCommandHandler(ILifeSkillService life) : ICommandHandler
{
    public string Name => "移动采药";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【移动采药#编号】");
        var (_, reply) = await life.MoveHerbAreaAsync(context.Message.SenderWxId, id, cancellationToken);
        return CommandResult.Reply(reply);
    }
}

public sealed class MineAfkCommandHandler(ILifeSkillService life) : ICommandHandler
{
    public string Name => "挖矿";
    public IEnumerable<string> Aliases => ["采矿"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        if (context.Args.Count > 0 && int.TryParse(context.Args[0], out var slot))
        {
            var (_, reply) = await life.MineOnceAsync(context.Message.SenderWxId, slot, cancellationToken);
            return CommandResult.Reply(reply);
        }
        var (_, reply2) = await life.StartMineAfkAsync(context.Message.SenderWxId, cancellationToken);
        return CommandResult.Reply(reply2);
    }
}

public sealed class EndMineCommandHandler(ILifeSkillService life) : ICommandHandler
{
    public string Name => "结束挖矿";
    public IEnumerable<string> Aliases => ["结束采矿"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var (_, reply) = await life.EndMineAfkAsync(context.Message.SenderWxId, cancellationToken);
        return CommandResult.Reply(reply);
    }
}

public sealed class HerbAfkCommandHandler(ILifeSkillService life) : ICommandHandler
{
    public string Name => "采药";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        if (context.Args.Count > 0 && int.TryParse(context.Args[0], out var slot))
        {
            var (_, reply) = await life.HerbOnceAsync(context.Message.SenderWxId, slot, cancellationToken);
            return CommandResult.Reply(reply);
        }
        var (_, reply2) = await life.StartHerbAfkAsync(context.Message.SenderWxId, cancellationToken);
        return CommandResult.Reply(reply2);
    }
}

public sealed class EndHerbCommandHandler(ILifeSkillService life) : ICommandHandler
{
    public string Name => "结束采药";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var (_, reply) = await life.EndHerbAfkAsync(context.Message.SenderWxId, cancellationToken);
        return CommandResult.Reply(reply);
    }
}

public sealed class AlchemyBagCommandHandler(ILifeSkillService life) : ICommandHandler
{
    public string Name => "炼丹背包";
    public IEnumerable<string> Aliases => ["丹药背包"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var page = 1;
        if (context.Args.Count > 0 && int.TryParse(context.Args[0], out var p)) page = p;
        return CommandResult.Reply(await life.FormatAlchemyBagAsync(context.Message.SenderWxId, page, cancellationToken));
    }
}

public sealed class ForgeBagCommandHandler(ILifeSkillService life) : ICommandHandler
{
    public string Name => "锻造背包";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var page = 1;
        if (context.Args.Count > 0 && int.TryParse(context.Args[0], out var p)) page = p;
        return CommandResult.Reply(await life.FormatForgeBagAsync(context.Message.SenderWxId, page, cancellationToken));
    }
}

public sealed class AlchemyCommandHandler(ILifeSkillService life) : ICommandHandler
{
    public string Name => "炼丹";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【炼丹#编号】见【丹药背包】");
        var (_, reply) = await life.AlchemyAsync(context.Message.SenderWxId, id, cancellationToken);
        return CommandResult.Reply(reply);
    }
}

public sealed class BatchAlchemyCommandHandler(ILifeSkillService life) : ICommandHandler
{
    public string Name => "批量炼丹";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        if (context.Args.Count < 2 || !int.TryParse(context.Args[0], out var id) || !int.TryParse(context.Args[1], out var count))
            return CommandResult.Reply("用法：【批量炼丹#编号#数量】");
        var (_, reply) = await life.BatchAlchemyAsync(context.Message.SenderWxId, id, count, cancellationToken);
        return CommandResult.Reply(reply);
    }
}

public sealed class ForgeCommandHandler(ILifeSkillService life, INormalEquipmentForgeService equip, GameConfigStore config) : ICommandHandler
{
    public string Name => "锻造";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        if (context.Args.Count == 0 && config.IsNormalEquipmentActive)
            return CommandResult.Reply(await equip.FormatForgeMenuAsync(context.Message.SenderWxId, cancellationToken));
        if (context.Args.Count >= 2 && config.IsNormalEquipmentActive)
        {
            var (_, reply) = await equip.ForgeAsync(context.Message.SenderWxId, context.Args[0], context.Args[1], cancellationToken);
            return CommandResult.Reply(reply);
        }
        if (context.Args.Count >= 2)
        {
            var (_, reply) = await life.ForgeByRealmSlotAsync(context.Message.SenderWxId, context.Args[0], context.Args[1], cancellationToken);
            return CommandResult.Reply(reply);
        }
        if (int.TryParse(context.Args.FirstOrDefault(), out var id))
        {
            var (_, reply) = await life.ForgeAsync(context.Message.SenderWxId, id, cancellationToken);
            return CommandResult.Reply(reply);
        }
        return CommandResult.Reply("用法：【锻造#境界#部位】如【锻造#1#武器】");
    }
}

public sealed class UsePillCommandHandler(ILifeSkillService life) : ICommandHandler
{
    public string Name => "丹药";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        if (context.Args.Count == 0)
            return CommandResult.Reply(await life.FormatMyPillsAsync(context.Message.SenderWxId, cancellationToken));
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【丹药#编号】或【丹药】查看列表");
        var (_, reply) = await life.UsePillAsync(context.Message.SenderWxId, id, cancellationToken);
        return CommandResult.Reply(reply);
    }
}
