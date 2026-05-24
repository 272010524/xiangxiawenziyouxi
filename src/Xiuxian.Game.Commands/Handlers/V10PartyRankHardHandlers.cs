using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.HardDungeons;
using Xiuxian.Game.Abstractions.Team;
using Xiuxian.Game.Abstractions.Rank;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class CreatePartyHandler(ITeamService party) : ICommandHandler
{
    public string Name => "创建队伍";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await party.CreatePartyAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class InvitePartyHandler(ITeamService party) : ICommandHandler
{
    public string Name => "邀请组队";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!long.TryParse(context.Args.FirstOrDefault(), out var uid))
            return CommandResult.Reply("用法：【邀请组队#UID】");
        var (ok, reply) = await party.InviteMemberAsync(context.Message.SenderWxId, uid, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class MyPartyHandler(ITeamService party) : ICommandHandler
{
    public string Name => "我的队伍";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await party.ShowPartyAsync(context.Message.SenderWxId, ct));
}

public sealed class LeavePartyHandler(ITeamService party) : ICommandHandler
{
    public string Name => "退出队伍";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await party.LeavePartyAsync(context.Message.SenderWxId, ct);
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
        var (ok, reply) = await hard.EnterHardDungeonAsync(context.Message.SenderWxId, id, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ClaimHardDungeonHandler(IHardDungeonService hard) : ICommandHandler
{
    public string Name => "领取困难副本";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await hard.ClaimHardDungeonAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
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
        var (ok, reply) = await rank.MatchAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class RankLeaderboardHandler(IRank3v3Service rank) : ICommandHandler
{
    public string Name => "排位榜";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await rank.LeaderboardAsync(ct));
}
