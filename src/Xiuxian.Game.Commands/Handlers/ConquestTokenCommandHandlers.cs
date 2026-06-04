using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Conquest;
using Xiuxian.Game.Core.Conquest;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class ConquestTokenHomeHandler(IConquestTokenService conquest) : ICommandHandler
{
    public string Name => "征伐令";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await conquest.ShowHomeAsync(ctx.Message.SenderWxId, ct));
}

public sealed class ConquestBuyTokenHandler(IConquestTokenService conquest) : ICommandHandler
{
    public string Name => "购买征伐令";
    public IEnumerable<string> Aliases => ["购买征伐令#数量"];
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        if (!TryParseCount(ctx, out var n)) return CommandResult.Reply("用法：【购买征伐令#数量】");
        var (ok, reply) = await conquest.BuyTokensAsync(ctx.Message.SenderWxId, n, ct);
        return CommandResult.Reply(reply);
    }

    private static bool TryParseCount(CommandContext ctx, out int n)
    {
        n = 0;
        if (ctx.Args.Count > 0 && int.TryParse(ctx.Args[0], out n)) return n > 0;
        var hash = ctx.CommandName.IndexOf('#');
        if (hash >= 0 && int.TryParse(ctx.CommandName[(hash + 1)..], out n)) return n > 0;
        return false;
    }
}

public sealed class ConquestOpenHandler(IConquestTokenService conquest) : ICommandHandler
{
    public string Name => "开启征伐令";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await conquest.OpenInChatAsync(ctx.Message.SenderWxId, ctx.Message.ChatId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ConquestSweepHandler(IConquestTokenService conquest) : ICommandHandler
{
    public string Name => "扫荡征伐令";
    public IEnumerable<string> Aliases => ["扫荡征伐令#次数"];
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        if (!TryParseCount(ctx, out var n)) return CommandResult.Reply("用法：【扫荡征伐令#次数】");
        var (ok, reply) = await conquest.SweepAsync(ctx.Message.SenderWxId, n, ct);
        return CommandResult.Reply(reply);
    }

    private static bool TryParseCount(CommandContext ctx, out int n)
    {
        n = 0;
        if (ctx.Args.Count > 0 && int.TryParse(ctx.Args[0], out n)) return n > 0;
        var hash = ctx.CommandName.IndexOf('#');
        if (hash >= 0 && int.TryParse(ctx.CommandName[(hash + 1)..], out n)) return n > 0;
        return false;
    }
}

public sealed class ConquestHireHandler(IConquestTokenService conquest) : ICommandHandler
{
    public string Name => "雇佣";
    public IEnumerable<string> Aliases => ["雇佣#数量", "雇佣#玩家#数量"];
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        string? target = null;
        int count;
        if (ctx.Args.Count >= 2 && int.TryParse(ctx.Args[^1], out count))
            target = ctx.Args[0];
        else if (ctx.Args.Count == 1 && int.TryParse(ctx.Args[0], out count))
        { }
        else if (!TryParseFromCommand(ctx.CommandName, out count))
            return CommandResult.Reply("用法：【雇佣#数量】或【雇佣#玩家#数量】");
        else if (count < 1)
            return CommandResult.Reply("用法：【雇佣#数量】");

        var (ok, reply) = await conquest.HireAsync(ctx.Message.SenderWxId, count, target, ct);
        return CommandResult.Reply(reply);
    }

    private static bool TryParseFromCommand(string cmd, out int n)
    {
        n = 0;
        var parts = cmd.Split('#', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2 && int.TryParse(parts[^1], out n) && n > 0;
    }
}

public sealed class ConquestMercenaryMenuHandler(IConquestTokenService conquest) : ICommandHandler
{
    public string Name => "征伐雇佣令";
    public IEnumerable<string> Aliases => ["雇佣令"];
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await conquest.ShowMercenaryAsync(ctx.Message.SenderWxId, ct));
}

public sealed class ConquestUseMercenaryHandler(IConquestTokenService conquest) : ICommandHandler
{
    public string Name => "使用雇佣令";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await conquest.UseMercenaryAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ConquestOpenMercenaryHandler(IConquestBeastParticipationService participation) : ICommandHandler
{
    public string Name => "开启雇佣令";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await participation.OpenMercenaryAsync(ctx.Message.SenderWxId, ctx.Message.ChatId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ConquestSweepMercenaryHandler(IConquestBeastParticipationService participation) : ICommandHandler
{
    public string Name => "扫荡雇佣令";
    public IEnumerable<string> Aliases => ["扫荡雇佣令#次数"];
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        if (!TryParseCount(ctx, out var n)) return CommandResult.Reply("用法：【扫荡雇佣令#次数】");
        var (ok, reply) = await participation.SweepMercenaryAsync(ctx.Message.SenderWxId, n, ct);
        return CommandResult.Reply(reply);
    }

    private static bool TryParseCount(CommandContext ctx, out int n)
    {
        n = 0;
        if (ctx.Args.Count > 0 && int.TryParse(ctx.Args[0], out n)) return n > 0;
        var hash = ctx.CommandName.IndexOf('#');
        return hash >= 0 && int.TryParse(ctx.CommandName[(hash + 1)..], out n) && n > 0;
    }
}

public sealed class ConquestRecordsHandler(IConquestTokenService conquest) : ICommandHandler
{
    public string Name => "征伐记录";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await conquest.ShowRecordsAsync(ctx.Message.SenderWxId, ct));
}

public sealed class GmConquestTokenHandler(XiuxianDbContext db, ConquestTokenGmOps gm) : ICommandHandler
{
    public string Name => "GM征伐令";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var deny = await GmGuard.RequireGmAsync(db, ctx, ct);
        if (deny is not null) return deny;
        if (ctx.Args.Count < 3) return CommandResult.Reply("格式：GM征伐令#玩家#增加|减少|设置#数量");
        if (!int.TryParse(ctx.Args[2], out var amount)) return CommandResult.Reply("❌数量无效");
        var (ok, reply) = await gm.AdjustTokensAsync(ctx.Message.SenderWxId, ctx.Args[0], ctx.Args[1], amount, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class GmConquestDailyHandler(XiuxianDbContext db, ConquestTokenGmOps gm) : ICommandHandler
{
    public string Name => "GM征伐次数";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var deny = await GmGuard.RequireGmAsync(db, ctx, ct);
        if (deny is not null) return deny;
        if (ctx.Args.Count < 2) return CommandResult.Reply("格式：GM征伐次数#玩家#增加|减少|设置|无限|取消无限|重置#数量");
        var action = ctx.Args[1];
        var amount = action is "无限" or "取消无限" or "重置" ? 0
            : ctx.Args.Count >= 3 && int.TryParse(ctx.Args[2], out var n) ? n : 0;
        var (ok, reply) = await gm.AdjustDailyAsync(ctx.Message.SenderWxId, ctx.Args[0], action, amount, ct);
        return CommandResult.Reply(reply);
    }
}
