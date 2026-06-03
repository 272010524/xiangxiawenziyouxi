using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Dungeons;
using Xiuxian.Game.Abstractions.ExpeditionDungeons;
using Xiuxian.Game.Abstractions.HardDungeons;
using Xiuxian.Game.Abstractions.RunRing;
using Xiuxian.Game.Core.Gm;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class DungeonListHandler(IDungeonService dungeon) : ICommandHandler
{
    public string Name => "副本";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var page = int.TryParse(context.Args.FirstOrDefault(), out var p) ? p : 1;
        return CommandResult.Reply(await dungeon.ListDungeonsAsync(context.Message.SenderWxId, page, cancellationToken));
    }
}

public sealed class EnterDungeonHandler(IDungeonService dungeon, IExpeditionDungeonService expeditionDungeon) : ICommandHandler
{
    public string Name => "进入副本";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
        {
            var (expOk, expReply) = await expeditionDungeon.TryEnterPreparedAsync(
                context.Message.SenderWxId, cancellationToken);
            if (expOk) return CommandResult.Reply(expReply);
            if (!string.Equals(expReply, "not_expedition_party", StringComparison.Ordinal))
                return CommandResult.Reply(expReply);

            var (_, preparedReply) = await dungeon.EnterPreparedDungeonAsync(context.Message.SenderWxId, cancellationToken);
            return CommandResult.Reply(preparedReply ?? "");
        }
        var (_, reply) = await dungeon.EnterDungeonAsync(context.Message.SenderWxId, id, cancellationToken);
        return CommandResult.Reply(reply ?? "");
    }
}

public sealed class StartDungeonChallengeHandler(
    IDungeonService dungeon,
    IHardDungeonService hard,
    IExpeditionDungeonService expeditionDungeon) : ICommandHandler
{
    public string Name => "开始挑战";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var (hardOk, hardReply) = await hard.FightRoundAsync(context.Message.SenderWxId, cancellationToken);
        if (hardOk)
            return CommandResult.Reply(hardReply ?? "");
        if (!string.Equals(hardReply, "未进入困难副本", StringComparison.Ordinal))
            return CommandResult.Reply(hardReply ?? "");

        var (expOk, expReply) = await expeditionDungeon.FightRoundAsync(context.Message.SenderWxId, hard: false, cancellationToken);
        if (expOk)
            return CommandResult.Reply(expReply ?? "");
        if (!string.Equals(expReply, "未进入征伐副本", StringComparison.Ordinal))
            return CommandResult.Reply(expReply ?? "");

        var (hardExpOk, hardExpReply) = await expeditionDungeon.FightRoundAsync(context.Message.SenderWxId, hard: true, cancellationToken);
        if (hardExpOk)
            return CommandResult.Reply(hardExpReply ?? "");
        if (!string.Equals(hardExpReply, "未进入困难征伐副本", StringComparison.Ordinal))
            return CommandResult.Reply(hardExpReply ?? "");

        var (_, reply) = await dungeon.StartPreparedDungeonChallengeAsync(context.Message.SenderWxId, cancellationToken);
        return CommandResult.Reply(reply ?? "");
    }
}

public sealed class SweepDungeonHandler(IDungeonService dungeon) : ICommandHandler
{
    public string Name => "扫荡副本";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【扫荡副本#编号】");
        var (_, reply) = await dungeon.SweepDungeonAsync(context.Message.SenderWxId, id, cancellationToken);
        return CommandResult.Reply(reply ?? "");
    }
}

public sealed class ClaimDungeonHandler(IDungeonService dungeon) : ICommandHandler
{
    public string Name => "领取副本";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var (_, reply) = await dungeon.ClaimDungeonAsync(context.Message.SenderWxId, cancellationToken);
        return CommandResult.Reply(reply ?? "");
    }
}

public sealed class RunRingHandler(IRunRingService runRing) : ICommandHandler
{
    public string Name => "跑环";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken) =>
        CommandResult.Reply(await runRing.ShowRunRingAsync(context.Message.SenderWxId, cancellationToken));
}

public sealed class SubmitEquipmentRunRingHandler(IRunRingService runRing) : ICommandHandler
{
    public string Name => "提交装备";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var bagId))
            return CommandResult.Reply("用法：【提交装备#背包编号】（跑环征伐装备任务时）");
        var (_, reply) = await runRing.SubmitEquipmentForRunRingAsync(context.Message.SenderWxId, bagId, cancellationToken);
        return CommandResult.Reply(reply ?? "");
    }
}

public sealed class SubmitRunRingHandler(IRunRingService runRing) : ICommandHandler
{
    public string Name => "提交跑环";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var (_, reply) = await runRing.SubmitRunRingAsync(context.Message.SenderWxId, cancellationToken);
        return CommandResult.Reply(reply ?? "");
    }
}

public sealed class RunRingResetHandler(IRunRingService runRing) : ICommandHandler
{
    public string Name => "跑环重置";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var (_, reply) = await runRing.ResetRunRingAsync(context.Message.SenderWxId, cancellationToken);
        return CommandResult.Reply(reply ?? "");
    }
}

public sealed class GmRunRingClearHandler(XiuxianDbContext db, IRunRingService runRing) : ICommandHandler
{
    public string Name => "GM跑环清空";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        var deny = await GmGuard.RequireGmAsync(db, context, cancellationToken);
        if (deny is not null) return deny;
        var target = context.Args.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(target))
            return CommandResult.Reply("格式：【GM跑环清空#玩家】");
        var wxId = target is "自己" or "我"
            ? context.Message.SenderWxId
            : (await db.Players.FirstOrDefaultAsync(
                p => p.WxId == target || p.NickName == target, cancellationToken))?.WxId;
        if (wxId is null) return CommandResult.Reply($"未找到玩家：{target}");
        var (_, reply) = await runRing.AdminClearRunRingAsync(wxId, cancellationToken);
        return CommandResult.Reply(reply ?? "");
    }
}
