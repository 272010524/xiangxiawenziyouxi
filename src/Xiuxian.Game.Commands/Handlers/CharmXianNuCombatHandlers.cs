using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Combat;
using Xiuxian.Game.Abstractions.Guild;
using Xiuxian.Game.Abstractions.Social;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class MyCharmHandler(ICharmService charm) : ICommandHandler
{
    public string Name => "我的魅力";
    public IEnumerable<string> Aliases => ["魅力"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await charm.ShowMyCharmAsync(context.Message.SenderWxId, ct));
}

public sealed class CharmLeaderboardHandler(ICharmService charm) : ICommandHandler
{
    public string Name => "魅力榜";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await charm.ShowLeaderboardAsync(ct));
}

public sealed class GiveFlowersHandler(ICharmService charm) : ICommandHandler
{
    public string Name => "赠送鲜花";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (context.Args.Count < 2 ||
            !long.TryParse(context.Args[0], out var uid) ||
            !int.TryParse(context.Args[1], out var count))
            return CommandResult.Reply("用法：【赠送鲜花#对方UID#数量】");
        var (ok, reply) = await charm.GiveFlowersAsync(context.Message.SenderWxId, uid, count, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class XianNuMenuHandler(IXianNuService xianNu) : ICommandHandler
{
    public string Name => "仙奴";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await xianNu.ShowMenuAsync(context.Message.SenderWxId, ct));
}

public sealed class BuyXianNuHandler(IXianNuService xianNu) : ICommandHandler
{
    public string Name => "购买仙奴";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!long.TryParse(context.Args.FirstOrDefault(), out var uid))
            return CommandResult.Reply("用法：【购买仙奴#对方UID】");
        var (ok, reply) = await xianNu.BuyContractAsync(context.Message.SenderWxId, uid, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class RansomXianNuHandler(IXianNuService xianNu) : ICommandHandler
{
    public string Name => "赎身";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await xianNu.RansomSelfAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ReleaseXianNuHandler(IXianNuService xianNu) : ICommandHandler
{
    public string Name => "释放仙奴";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!long.TryParse(context.Args.FirstOrDefault(), out var uid))
            return CommandResult.Reply("用法：【释放仙奴#对方UID】");
        var (ok, reply) = await xianNu.ReleaseSlaveAsync(context.Message.SenderWxId, uid, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class XianNu3v3Handler(IXianNuService xianNu) : ICommandHandler
{
    public string Name => "仙奴3V3";
    public IEnumerable<string> Aliases => ["仙奴3v3"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (context.Args.Count < 2 ||
            !long.TryParse(context.Args[0], out var uid) ||
            !long.TryParse(context.Args[1], out var bet))
            return CommandResult.Reply("用法：【仙奴3V3#对方UID#赌注灵晶】");
        var (ok, reply) = await xianNu.Challenge3v3Async(context.Message.SenderWxId, uid, bet, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ForfeitCombatHandler(IRealtimeCombatService combat) : ICommandHandler
{
    public string Name => "退出战斗";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await combat.ForfeitAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class GuildWarBoardHandler(IGuildWarService war) : ICommandHandler
{
    public string Name => "仙盟战榜";
    public IEnumerable<string> Aliases => ["天庭战榜", "盟战榜"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await war.ShowSeasonBoardAsync(ct));
}
