using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Core.Gm;
using Xiuxian.Game.Core.Kunlun.Trial;
using IKunlunTrialService = Xiuxian.Game.Abstractions.Kunlun.IKunlunTrialService;
using IKunlunTrialCombatService = Xiuxian.Game.Abstractions.Kunlun.IKunlunTrialCombatService;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class KunlunTrialHomeHandler(IKunlunTrialService trial) : ICommandHandler
{
    public string Name => "昆仑试炼";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await trial.ShowHomeAsync(ctx.Message.SenderWxId, ct));
}

public sealed class KunlunTrialRulesHandler(IKunlunTrialService trial) : ICommandHandler
{
    public string Name => "试炼规则";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await trial.ShowRulesAsync(ct));
}

public sealed class KunlunTrialRecordsHandler(IKunlunTrialService trial) : ICommandHandler
{
    public string Name => "试炼记录";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await trial.ShowRecordsAsync(ctx.Message.SenderWxId, ct));
}

public sealed class KunlunTrialMeritHandler(IKunlunTrialService trial) : ICommandHandler
{
    public string Name => "试炼战功";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await trial.ShowMeritAsync(ctx.Message.SenderWxId, ct));
}

public sealed class KunlunTrialRankHandler(IKunlunTrialService trial) : ICommandHandler
{
    public string Name => "试炼段位";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await trial.ShowRankAsync(ctx.Message.SenderWxId, ct));
}

public sealed class KunlunTrialMatchHandler(IKunlunTrialService trial) : ICommandHandler
{
    public string Name => "匹配试炼";
    public IEnumerable<string> Aliases => ["匹配试炼#1V1", "匹配试炼#2V2", "匹配试炼#3V3"];
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var mode = ParseMode(ctx);
        var (ok, reply) = await trial.StartMatchAsync(ctx.Message.SenderWxId, mode, ct);
        return CommandResult.Reply(reply);
    }

    private static string? ParseMode(CommandContext ctx)
    {
        var cmd = ctx.CommandName;
        var hash = cmd.IndexOf('#');
        if (hash >= 0 && hash < cmd.Length - 1) return cmd[(hash + 1)..];
        if (ctx.Args.Count > 0) return ctx.Args[0];
        return null;
    }
}

public sealed class KunlunTrialCancelHandler(IKunlunTrialService trial) : ICommandHandler
{
    public string Name => "取消试炼";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await trial.CancelMatchAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class KunlunTrialInstantHandler(IKunlunTrialService trial) : ICommandHandler
{
    public string Name => "即时试炼";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await trial.StartInstantTrialAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ClearTrialAfkBanHandler(IKunlunTrialService trial) : ICommandHandler
{
    public string Name => "消除试炼挂机惩罚";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await trial.ClearTrialAfkBanAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class KunlunTrialEnterHandler(IKunlunTrialService trial) : ICommandHandler
{
    public string Name => "进入试炼";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await trial.EnterTrialAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class KunlunTrialMoveHandler(IKunlunTrialCombatService combat) : ICommandHandler
{
    public string Name => "移动试炼";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await combat.MoveTrialAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class KunlunTrialReviveHandler(IKunlunTrialCombatService combat) : ICommandHandler
{
    public string Name => "复活试炼";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await combat.ReviveTrialAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class GmTrialEntriesHandler(XiuxianDbContext db, KunlunTrialGmOps gm) : ICommandHandler
{
    public string Name => "GM试炼次数";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var deny = await GmGuard.RequireGmAsync(db, ctx, ct);
        if (deny is not null) return deny;
        if (ctx.Args.Count < 2) return CommandResult.Reply("格式：GM试炼次数#玩家#增加|减少|设置|无限|取消无限#数量");
        var target = ctx.Args[0];
        var action = ctx.Args[1];
        var amount = action is "无限" or "取消无限" ? 0 : ctx.Args.Count >= 3 && int.TryParse(ctx.Args[2], out var n) ? n : 0;
        var (ok, reply) = await gm.ConfigureEntriesAsync(ctx.Message.SenderWxId, target, action, amount, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class GmTrialMeritHandler(XiuxianDbContext db, KunlunTrialGmOps gm) : ICommandHandler
{
    public string Name => "GM试炼战功";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var deny = await GmGuard.RequireGmAsync(db, ctx, ct);
        if (deny is not null) return deny;
        if (ctx.Args.Count < 3) return CommandResult.Reply("格式：GM试炼战功#玩家#增加|减少|设置#数量");
        if (!int.TryParse(ctx.Args[2], out var amount)) return CommandResult.Reply("❌数量无效");
        var (ok, reply) = await gm.ConfigureMeritAsync(ctx.Message.SenderWxId, ctx.Args[0], ctx.Args[1], amount, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class GmTrialRankHandler(XiuxianDbContext db, KunlunTrialGmOps gm) : ICommandHandler
{
    public string Name => "GM试炼段位";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var deny = await GmGuard.RequireGmAsync(db, ctx, ct);
        if (deny is not null) return deny;
        if (ctx.Args.Count < 2) return CommandResult.Reply("格式：GM试炼段位#玩家#段位[#星]");
        int? stars = ctx.Args.Count >= 3 && int.TryParse(ctx.Args[2], out var s) ? s : null;
        var (ok, reply) = await gm.SetRankAsync(ctx.Message.SenderWxId, ctx.Args[0], ctx.Args[1], stars, ct);
        return CommandResult.Reply(reply);
    }
}
