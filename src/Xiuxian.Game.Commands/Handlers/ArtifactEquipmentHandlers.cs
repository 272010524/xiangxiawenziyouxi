using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Equipment;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class ArtifactMenuHandler(IArtifactEquipmentService svc) : ICommandHandler
{
    public string Name => "仙器";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await svc.ShowMenuAsync(ct));
}

public sealed class BlankForgeMenuHandler(IArtifactEquipmentService svc) : ICommandHandler
{
    public string Name => "锻造器胚";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await svc.ShowBlankForgeAsync(context.Message.SenderWxId, ct));
}

public sealed class PutBlankForgeHandler(IArtifactEquipmentService svc) : ICommandHandler
{
    public string Name => "放入锻造";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (context.Args.Count < 2
            || !int.TryParse(context.Args[0], out var slot)
            || !int.TryParse(context.Args[1], out var id))
            return CommandResult.Reply("用法：【放入锻造#位置#背包编号】");
        var (ok, reply) = await svc.PutBlankMaterialAsync(context.Message.SenderWxId, slot, id, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ClearBlankForgeHandler(IArtifactEquipmentService svc) : ICommandHandler
{
    public string Name => "清空锻造";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await svc.ClearBlankForgeAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class StartBlankForgeHandler(IArtifactEquipmentService svc) : ICommandHandler
{
    public string Name => "开始锻造";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await svc.FinishBlankForgeAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ForgeArtifactHandler(IArtifactEquipmentService svc) : ICommandHandler
{
    public string Name => "锻造仙器";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (context.Args.Count < 2)
            return CommandResult.Reply("用法：【锻造仙器#境界key#部位】");
        var (ok, reply) = await svc.ForgeArtifactAsync(
            context.Message.SenderWxId, context.Args[0], context.Args[1], ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ForgeSetArtifactHandler(IArtifactEquipmentService svc) : ICommandHandler
{
    public string Name => "锻造套装仙器";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (context.Args.Count < 2)
            return CommandResult.Reply("用法：【锻造套装仙器#境界#部位】");
        var setKey = context.Args.Count > 2 ? context.Args[2] : null;
        var (ok, reply) = await svc.ForgeSetArtifactAsync(
            context.Message.SenderWxId, context.Args[0], context.Args[1], setKey, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class GrowthTransferMenuHandler(IArtifactEquipmentService svc) : ICommandHandler
{
    public string Name => "成长值转移";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await svc.ShowGrowthTransferAsync(context.Message.SenderWxId, ct));
}

public sealed class PutGrowthArtifactHandler(IArtifactEquipmentService svc) : ICommandHandler
{
    public string Name => "放入仙器";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (context.Args.Count < 2
            || !int.TryParse(context.Args[0], out var slot)
            || !int.TryParse(context.Args[1], out var id))
            return CommandResult.Reply("用法：【放入仙器#1#编号】");
        var (ok, reply) = await svc.PutGrowthTransferAsync(context.Message.SenderWxId, slot, id, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class StartGrowthTransferHandler(IArtifactEquipmentService svc) : ICommandHandler
{
    public string Name => "开始成长转移";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await svc.ExecuteGrowthTransferAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class FuseArtifactGrowthHandler(IArtifactEquipmentService svc) : ICommandHandler
{
    public string Name => "融合仙器";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (context.Args.Count < 2
            || !int.TryParse(context.Args[0], out var host)
            || !int.TryParse(context.Args[1], out var feed))
            return CommandResult.Reply("用法：【融合仙器#身上编号#材料编号】");
        var (ok, reply) = await svc.FuseGrowthAsync(context.Message.SenderWxId, host, feed, ct);
        return CommandResult.Reply(reply);
    }
}
