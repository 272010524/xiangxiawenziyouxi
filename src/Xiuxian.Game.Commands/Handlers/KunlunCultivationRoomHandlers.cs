using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Kunlun;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class KunlunCultivationMenuHandler(IKunlunCultivationRoomService room) : ICommandHandler
{
    public string Name => "昆仑山修炼";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await room.ShowMenuAsync(ctx.Message.SenderWxId, ct));
}

public sealed class EnterKunlunRoomHandler(IKunlunCultivationRoomService room) : ICommandHandler
{
    public string Name => "移动修炼室";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var slot = ctx.Args.Count > 0 && int.TryParse(ctx.Args[0], out var s) ? s : 1;
        var (ok, reply) = await room.EnterRoomAsync(ctx.Message.SenderWxId, slot, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class EndKunlunCultivateHandler(IKunlunCultivationRoomService room) : ICommandHandler
{
    public string Name => "结束修炼";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await room.EndCultivateAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class InviteDualCultivateHandler(IKunlunCultivationRoomService room) : ICommandHandler
{
    public string Name => "邀请双人修炼";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var target = ctx.FirstMentionedWxId;
        var (ok, reply) = await room.InviteDualAsync(ctx.Message.SenderWxId, target, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class AcceptDualCultivateHandler(IKunlunCultivationRoomService room) : ICommandHandler
{
    public string Name => "同意修炼";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await room.AcceptDualAsync(ctx.Message.SenderWxId, ctx.FirstMentionedWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class EndDualCultivateHandler(IKunlunCultivationRoomService room) : ICommandHandler
{
    public string Name => "结束双人修炼";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await room.EndDualAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ClaimDualCultivateHandler(IKunlunCultivationRoomService room) : ICommandHandler
{
    public string Name => "领取双人修炼";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await room.ClaimDualAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}
