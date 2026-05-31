using Xiuxian.Game.Abstractions.Battlefield;
using Xiuxian.Game.Abstractions.Commands;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class StartBattlefieldMatchHandler(IBattlefieldMatchService match) : ICommandHandler
{
    public string Name => "匹配战场";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await match.StartMatchAsync(ctx.Message.SenderWxId, ctx.Message.ChatId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class CancelBattlefieldMatchHandler(IBattlefieldMatchService match) : ICommandHandler
{
    public string Name => "取消匹配战场";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await match.CancelMatchAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class CreateBattlefieldTeamHandler(IBattlefieldMatchService match) : ICommandHandler
{
    public string Name => "创建战场队伍";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await match.CreateTeamAsync(ctx.Message.SenderWxId, ctx.Message.ChatId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class InviteBattlefieldTeamHandler(IBattlefieldMatchService match) : ICommandHandler
{
    public string Name => "邀请战场组队";
    public IEnumerable<string> Aliases => ["邀请战场"];
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(ctx.FirstMentionedWxId))
            return CommandResult.Reply("用法：【@玩家 邀请战场组队】");
        var (ok, reply) = await match.InviteAsync(ctx.Message.SenderWxId, ctx.FirstMentionedWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class AcceptBattlefieldTeamHandler(IBattlefieldMatchService match) : ICommandHandler
{
    public string Name => "同意战场";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await match.AcceptTeamAsync(ctx.Message.SenderWxId, ctx.Message.ChatId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ShowBattlefieldTeamHandler(IBattlefieldMatchService match) : ICommandHandler
{
    public string Name => "战场队伍";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await match.ShowTeamAsync(ctx.Message.SenderWxId, ct));
}

public sealed class DisbandBattlefieldTeamHandler(IBattlefieldMatchService match) : ICommandHandler
{
    public string Name => "解散战场队伍";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await match.DisbandTeamAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class LeaveBattlefieldTeamHandler(IBattlefieldMatchService match) : ICommandHandler
{
    public string Name => "退出战场队伍";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var (ok, reply) = await match.LeaveTeamAsync(ctx.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class KickBattlefieldMemberHandler(IBattlefieldMatchService match) : ICommandHandler
{
    public string Name => "踢出玩家";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        if (!int.TryParse(ctx.Args.FirstOrDefault(), out var slot))
            return CommandResult.Reply("用法：【踢出玩家#编号】");
        var (ok, reply) = await match.KickMemberAsync(ctx.Message.SenderWxId, slot, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class FriendlyBattlefieldIntelHandler(IBattlefieldMatchService match) : ICommandHandler
{
    public string Name => "我方战场";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await match.ShowFriendlyTeamAsync(ctx.Message.SenderWxId, ct));
}

public sealed class EnemyBattlefieldIntelHandler(IBattlefieldMatchService match) : ICommandHandler
{
    public string Name => "敌方战场";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await match.ShowEnemyTeamAsync(ctx.Message.SenderWxId, ct));
}

public sealed class PreBattleDataHandler(IBattlefieldMatchService match) : ICommandHandler
{
    public string Name => "战前数据";
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct) =>
        CommandResult.Reply(await match.ShowPreBattleDataAsync(ctx.Message.SenderWxId, ct));
}
