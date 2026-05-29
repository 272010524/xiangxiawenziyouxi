using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Combat;
using Xiuxian.Game.Abstractions.Dungeons;
using Xiuxian.Game.Abstractions.ExpeditionDungeons;
using Xiuxian.Game.Abstractions.HardDungeons;
using Xiuxian.Game.Abstractions.Rank;
using Xiuxian.Game.Abstractions.Team;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class CreatePartyHandler(ITeamService party, IDungeonService dungeon) : ICommandHandler
{
    public string Name => "创建队伍";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (int.TryParse(context.Args.FirstOrDefault(), out var dungeonId))
        {
            var (_, dungeonReply) = await dungeon.PrepareDungeonPartyAsync(context.Message.SenderWxId, dungeonId, ct);
            return CommandResult.Reply(dungeonReply);
        }

        var (_, reply) = await party.CreatePartyAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class InvitePartyHandler(ITeamService party) : ICommandHandler
{
    public string Name => "邀请组队";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(context.FirstMentionedWxId))
        {
            var (_, byAtReply) = await party.InviteMemberByWxIdAsync(
                context.Message.SenderWxId,
                context.FirstMentionedWxId,
                ct);
            return CommandResult.Reply(byAtReply);
        }

        if (!long.TryParse(context.Args.FirstOrDefault(), out var uid))
            return CommandResult.Reply("用法：【@玩家 邀请组队】或【邀请组队#UID】");
        var (_, reply) = await party.InviteMemberAsync(context.Message.SenderWxId, uid, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class AcceptPartyHandler(ITeamService party) : ICommandHandler
{
    public string Name => "同意组队";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (_, reply) = await party.AcceptInviteAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class MyPartyHandler(ITeamService party, IRealtimeCombatService combat) : ICommandHandler
{
    public string Name => "我的队伍";
    public IEnumerable<string> Aliases => ["队伍状态"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var combatStatus = await combat.GetDungeonCombatStatusAsync(context.Message.SenderWxId, ct);
        if (combatStatus is not null)
            return CommandResult.Reply(combatStatus);
        return CommandResult.Reply(await party.ShowPartyAsync(context.Message.SenderWxId, ct));
    }
}

public sealed class LeavePartyHandler(ITeamService party) : ICommandHandler
{
    public string Name => "退出队伍";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (_, reply) = await party.LeavePartyAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class DisbandPartyHandler(ITeamService party) : ICommandHandler
{
    public string Name => "解散队伍";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (_, reply) = await party.DisbandPartyAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class HardDungeonListHandler(IHardDungeonService hard) : ICommandHandler
{
    public string Name => "困难副本";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await hard.ListHardDungeonsAsync(context.Message.SenderWxId, ct));
}

public sealed class EnterHardDungeonHandler(IHardDungeonService hard) : ICommandHandler
{
    public string Name => "进入困难副本";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【进入困难副本#编号】");
        var (_, reply) = await hard.EnterHardDungeonAsync(context.Message.SenderWxId, id, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class CreateHardPartyHandler(IHardDungeonService hard) : ICommandHandler
{
    public string Name => "创建困难队伍";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【创建困难队伍#编号】");
        var (_, reply) = await hard.CreateHardPartyAsync(context.Message.SenderWxId, id, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ClaimHardDungeonHandler(IHardDungeonService hard) : ICommandHandler
{
    public string Name => "领取困难副本";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【领取困难副本#编号】");
        var (_, reply) = await hard.ClaimHardDungeonAsync(context.Message.SenderWxId, id, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ResetHardDungeonHandler(IHardDungeonService hard) : ICommandHandler
{
    public string Name => "重置困难副本";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (_, reply) = await hard.ResetHardDungeonAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class DisbandHardDungeonHandler(IHardDungeonService hard) : ICommandHandler
{
    public string Name => "解散困难副本";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (_, reply) = await hard.DisbandHardDungeonAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ContinueChallengeHandler(
    IHardDungeonService hard,
    IExpeditionDungeonService expeditionDungeon,
    Xiuxian.Game.Abstractions.Expedition.IExpeditionService expedition) : ICommandHandler
{
    public string Name => "继续挑战";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (hardOk, hardReply) = await hard.ContinueHardDungeonAsync(context.Message.SenderWxId, ct);
        if (hardOk) return CommandResult.Reply(hardReply);

        var (expDungOk, expDungReply) = await expeditionDungeon.ContinueAsync(context.Message.SenderWxId, hard: false, ct);
        if (expDungOk) return CommandResult.Reply(expDungReply);

        var (hardExpOk, hardExpReply) = await expeditionDungeon.ContinueAsync(context.Message.SenderWxId, hard: true, ct);
        if (hardExpOk) return CommandResult.Reply(hardExpReply);

        var (expOk, expReply) = await expedition.ContinueFightAsync(context.Message.SenderWxId, ct);
        if (expOk) return CommandResult.Reply(expReply);

        return CommandResult.Reply("当前没有可继续的困难副本/征伐战斗");
    }
}

public sealed class Rank3v3Handler(IRank3v3Service rank) : ICommandHandler
{
    public string Name => "排位3V3";
    public IEnumerable<string> Aliases => ["排位"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await rank.ShowRankAsync(context.Message.SenderWxId, ct));
}

public sealed class MatchRankHandler(IRank3v3Service rank) : ICommandHandler
{
    public string Name => "匹配排位";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (_, reply) = await rank.MatchAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class RankLeaderboardHandler(IRank3v3Service rank) : ICommandHandler
{
    public string Name => "排位榜";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await rank.LeaderboardAsync(ct));
}
