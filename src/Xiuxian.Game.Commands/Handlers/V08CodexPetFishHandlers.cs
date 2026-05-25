using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Fishing;
using Xiuxian.Game.Abstractions.MapBoss;
using Xiuxian.Game.Abstractions.Pets;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class ChallengeBossHandler(IMapBossService boss) : ICommandHandler
{
    public string Name => "挑战BOSS";
    public IEnumerable<string> Aliases => ["挑战boss"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await boss.ChallengeBossAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class CodexHandler(IMapBossService boss) : ICommandHandler
{
    public string Name => "图鉴";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var page = context.Args.Count > 0 && int.TryParse(context.Args[0], out var p) ? p : 1;
        return CommandResult.Reply(await boss.ShowCodexAsync(context.Message.SenderWxId, page, ct));
    }
}

public sealed class CodexBagHandler(IMapBossService boss) : ICommandHandler
{
    public string Name => "图鉴背包";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await boss.ShowCodexBagAsync(context.Message.SenderWxId, ct));
}

public sealed class ActivateCodexHandler(IMapBossService boss) : ICommandHandler
{
    public string Name => "激活图鉴";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【激活图鉴#编号】");
        var (ok, reply) = await boss.ActivateCodexAsync(context.Message.SenderWxId, id, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class PetHandler(IPetService pets) : ICommandHandler
{
    public string Name => "灵宠";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await pets.ShowPetsAsync(context.Message.SenderWxId, ct));
}

public sealed class ClaimPetHandler(IPetService pets) : ICommandHandler
{
    public string Name => "领取灵宠";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var idx))
            return CommandResult.Reply("用法：【领取灵宠#编号】");
        var (ok, reply) = await pets.ClaimStarterPetAsync(context.Message.SenderWxId, idx, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class SwitchPetHandler(IPetService pets) : ICommandHandler
{
    public string Name => "切换灵宠";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var idx))
            return CommandResult.Reply("用法：【切换灵宠#编号】");
        var (ok, reply) = await pets.SetMainPetAsync(context.Message.SenderWxId, idx, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class MergePetHandler(IPetService pets) : ICommandHandler
{
    public string Name => "合成灵宠";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await pets.MergePetsAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class FishingHandler(IFishingService fishing) : ICommandHandler
{
    public string Name => "钓鱼";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await fishing.ShowFishingAsync(context.Message.SenderWxId, ct));
}

public sealed class CastFishingHandler(IFishingService fishing) : ICommandHandler
{
    public string Name => "抛竿";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var zone))
            return CommandResult.Reply("用法：【抛竿#水域编号】先【钓鱼】查看");
        var (ok, reply) = await fishing.CastAsync(context.Message.SenderWxId, zone, ct);
        return CommandResult.Reply(reply);
    }
}
