using Xiuxian.Game.Abstractions.Cave;
using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.SpiritVein;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class UpgradeCaveHandler(ICaveService cave) : ICommandHandler
{
    public string Name => "升级洞府";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await cave.UpgradeCaveAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class UpgradeSpiritArrayHandler(ICaveService cave) : ICommandHandler
{
    public string Name => "升级灵阵";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await cave.UpgradeSpiritArrayAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class SpiritVeinMenuHandler(ISpiritVeinService vein) : ICommandHandler
{
    public string Name => "灵脉争夺";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await vein.ShowSpiritVeinAsync(context.Message.SenderWxId, ct));
}

public sealed class ContendSpiritVeinHandler(ISpiritVeinService vein) : ICommandHandler
{
    public string Name => "争夺";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var slot))
            return CommandResult.Reply("用法：【争夺#据点编号】（需先【灵脉争夺】查看档位）");
        var (ok, reply) = await vein.ContendSlotAsync(context.Message.SenderWxId, slot, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class SpiritVeinLeaderboardHandler(ISpiritVeinService vein) : ICommandHandler
{
    public string Name => "灵脉排行";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await vein.LeaderboardAsync(context.Message.SenderWxId, ct));
}
