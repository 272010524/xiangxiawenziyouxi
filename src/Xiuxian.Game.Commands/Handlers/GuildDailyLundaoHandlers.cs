using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Daily;
using Xiuxian.Game.Abstractions.Guild;
using Xiuxian.Game.Abstractions.Lundao;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class GuildCommandHandler(IGuildService guild) : ICommandHandler
{
    public string Name => "仙盟";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await guild.ShowGuildAsync(context.Message.SenderWxId, ct));
}

public sealed class CreateGuildHandler(IGuildService guild) : ICommandHandler
{
    public string Name => "创建仙盟";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var name = context.Args.FirstOrDefault() ?? "";
        var (ok, reply) = await guild.CreateGuildAsync(context.Message.SenderWxId, name, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class GuildListHandler(IGuildService guild) : ICommandHandler
{
    public string Name => "仙盟列表";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await guild.ListGuildsAsync(ct));
}

public sealed class JoinGuildHandler(IGuildService guild) : ICommandHandler
{
    public string Name => "加入仙盟";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!long.TryParse(context.Args.FirstOrDefault(), out var id))
            return CommandResult.Reply("用法：【加入仙盟#仙盟ID】");
        var (ok, reply) = await guild.JoinGuildAsync(context.Message.SenderWxId, id, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class GuildDonateHandler(IGuildService guild) : ICommandHandler
{
    public string Name => "仙盟捐献";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var units))
            return CommandResult.Reply("用法：【仙盟捐献#倍数】1=100灵晶");
        var (ok, reply) = await guild.DonateAsync(context.Message.SenderWxId, units, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class LeaveGuildHandler(IGuildService guild) : ICommandHandler
{
    public string Name => "退出仙盟";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await guild.LeaveGuildAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class DailyCommandHandler(IDailyService daily) : ICommandHandler
{
    public string Name => "日常";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await daily.ShowDailyAsync(context.Message.SenderWxId, ct));
}

public sealed class DailyReminderHandler(IDailyService daily) : ICommandHandler
{
    public string Name => "日常提醒";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await daily.ShowReminderAsync(context.Message.SenderWxId, ct));
}

public sealed class ClaimDailyHandler(IDailyService daily) : ICommandHandler
{
    public string Name => "领取日常";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await daily.ClaimMilestonesAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class SignInCommandHandler(IDailyService daily) : ICommandHandler
{
    public string Name => "签到";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await daily.SignInAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class LundaoCommandHandler(ILundaoService lundao) : ICommandHandler
{
    public string Name => "轮道";
    public IEnumerable<string> Aliases => ["论道", "论战"];

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (context.Args.Count > 0 && int.TryParse(context.Args[0], out var idx))
        {
            var (ok, reply) = await lundao.ChallengeAsync(context.Message.SenderWxId, idx, ct);
            return CommandResult.Reply(reply);
        }
        return CommandResult.Reply(await lundao.ShowLundaoAsync(context.Message.SenderWxId, ct));
    }
}

public sealed class RematchLundaoHandler(ILundaoService lundao) : ICommandHandler
{
    public string Name => "重新匹配";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await lundao.RematchAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}
