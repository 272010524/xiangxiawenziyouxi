using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.SpiritRoot;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.SpiritualRoot;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class ViewSpiritualRootHandler(
    GameConfigStore config,
    ISpiritualRootGameplayService gameplay,
    ISpiritRootService legacy) : ICommandHandler
{
    public string Name => "查看灵根";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(config.IsSpiritualRootGameplayActive
            ? await gameplay.ShowRootAsync(context.Message.SenderWxId, ct)
            : await legacy.ShowSpiritRootAsync(context.Message.SenderWxId, ct));
}

public sealed class ViewSpiritualSkillsHandler(
    GameConfigStore config,
    ISpiritualRootGameplayService gameplay) : ICommandHandler
{
    public string Name => "查看技能";
    public IEnumerable<string> Aliases => ["技能增幅", "灵根技能"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!config.IsSpiritualRootGameplayActive)
            return CommandResult.Reply("❌灵根技能玩法未激活");
        return CommandResult.Reply(await gameplay.ShowSkillsAsync(context.Message.SenderWxId, ct));
    }
}

public sealed class LearnSpiritualSkillHandler(
    GameConfigStore config,
    ISpiritualRootGameplayService gameplay) : ICommandHandler
{
    public string Name => "学习技能";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!config.IsSpiritualRootGameplayActive)
            return CommandResult.Reply("❌灵根技能玩法未激活");
        var key = context.Args.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key))
            return CommandResult.Reply("用法：【学习技能#技能名】");
        var (ok, reply) = await gameplay.LearnSkillAsync(context.Message.SenderWxId, key, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class GmSpiritualRootHandler(XiuxianDbContext db, SpiritualRootGmOps gm) : ICommandHandler
{
    public string Name => "GM灵根";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var deny = await GmGuard.RequireGmAsync(db, ctx, ct);
        if (deny is not null) return deny;
        if (ctx.Args.Count < 2)
            return CommandResult.Reply("格式：GM灵根#玩家#清除|基础|变异|解锁基础#灵根");
        var rootArg = ctx.Args.Count >= 3 ? ctx.Args[2] : null;
        var (ok, reply) = await gm.AdjustRootAsync(ctx.Message.SenderWxId, ctx.Args[0], ctx.Args[1], rootArg, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class GmSpiritualAptitudeHandler(XiuxianDbContext db, SpiritualRootGmOps gm) : ICommandHandler
{
    public string Name => "GM资质";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var deny = await GmGuard.RequireGmAsync(db, ctx, ct);
        if (deny is not null) return deny;
        if (ctx.Args.Count < 3 || !int.TryParse(ctx.Args[2], out var value))
            return CommandResult.Reply("格式：GM资质#玩家#增加|减少|设置#数值");
        var (ok, reply) = await gm.AdjustAptitudeAsync(ctx.Message.SenderWxId, ctx.Args[0], ctx.Args[1], value, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class GmSpiritualSkillHandler(XiuxianDbContext db, SpiritualRootGmOps gm) : ICommandHandler
{
    public string Name => "GM技能";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var deny = await GmGuard.RequireGmAsync(db, ctx, ct);
        if (deny is not null) return deny;
        if (!TryParseGmSkillArgs(ctx.Args, out var target, out var skill, out var mode, out var value))
            return CommandResult.Reply("格式：GM技能#玩家#技能名#学会|清除|等级|经验#数值（或 GM技能#玩家#学习#技能名）");
        var (ok, reply) = await gm.AdjustSkillAsync(ctx.Message.SenderWxId, target, skill, mode, value, ct);
        return CommandResult.Reply(reply);
    }

    private static bool TryParseGmSkillArgs(
        IReadOnlyList<string> args, out string target, out string skill, out string mode, out int value)
    {
        target = skill = mode = "";
        value = 0;
        if (args.Count < 2) return false;
        target = args[0];
        static string Norm(string m) => m switch
        {
            "学习" => "学会",
            "清空" => "清除",
            "熟练度" => "等级",
            _ => m
        };
        static bool IsMode(string m) =>
            m is "学会" or "清除" or "等级" or "经验" or "学习" or "清空" or "熟练度";

        if (args.Count >= 3 && IsMode(args[1]))
        {
            mode = Norm(args[1]);
            skill = args[2];
            if (args.Count >= 4 && int.TryParse(args[3], out value)) return true;
            return mode is "学会" or "清除";
        }
        if (args.Count >= 4 && IsMode(args[2]))
        {
            skill = args[1];
            mode = Norm(args[2]);
            if (int.TryParse(args[3], out value)) return true;
            return mode is "学会" or "清除";
        }
        return false;
    }
}
