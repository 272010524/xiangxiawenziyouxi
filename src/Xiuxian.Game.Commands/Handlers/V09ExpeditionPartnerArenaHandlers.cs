using Xiuxian.Game.Abstractions.Arena;
using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Expedition;
using Xiuxian.Game.Abstractions.Partner;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class ExpeditionMenuHandler(IExpeditionService exp) : ICommandHandler
{
    public string Name => "征伐";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await exp.ShowExpeditionAsync(context.Message.SenderWxId, ct));
}

public sealed class StartDongzhengHandler(IExpeditionService exp) : ICommandHandler
{
    public string Name => "东征";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await exp.StartCampaignAsync(context.Message.SenderWxId, "dongzheng", ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class StartTwilightHandler(IExpeditionService exp) : ICommandHandler
{
    public string Name => "诸神黄昏";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await exp.StartCampaignAsync(context.Message.SenderWxId, "twilight", ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ExpeditionFightHandler(IExpeditionService exp) : ICommandHandler
{
    public string Name => "征伐挑战";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await exp.FightBossAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ClaimExpeditionHandler(IExpeditionService exp) : ICommandHandler
{
    public string Name => "领取征伐";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await exp.ClaimExpeditionAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class PartnerHandler(IPartnerService partner) : ICommandHandler
{
    public string Name => "道侣";
    public IEnumerable<string> Aliases => ["我的道侣", "结缘"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await partner.ShowPartnerAsync(context.Message.SenderWxId, ct));
}

public sealed class RequestPartnerHandler(IPartnerService partner) : ICommandHandler
{
    public string Name => "请求结缘";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!long.TryParse(context.Args.FirstOrDefault(), out var uid))
        {
            if (!string.IsNullOrWhiteSpace(context.FirstMentionedWxId))
            {
                var (_, byAtReply) = await partner.RequestPartnerByWxIdAsync(context.Message.SenderWxId, context.FirstMentionedWxId, ct);
                return CommandResult.Reply(byAtReply);
            }

            return CommandResult.Reply("用法：【@对方 请求结缘】或【请求结缘#对方UID】");
        }
        var (ok, reply) = await partner.RequestPartnerAsync(context.Message.SenderWxId, uid, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class AcceptPartnerHandler(IPartnerService partner) : ICommandHandler
{
    public string Name => "同意结缘";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await partner.AcceptPartnerAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class DualCultivateHandler(IPartnerService partner) : ICommandHandler
{
    public string Name => "双修";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await partner.DualCultivateAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class BreakPartnerHandler(IPartnerService partner) : ICommandHandler
{
    public string Name => "解除结缘";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await partner.BreakPartnerAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class EnterArenaHandler(IArenaService arena) : ICommandHandler
{
    public string Name => "进入比武场";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await arena.EnterArenaAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class LeaveArenaHandler(IArenaService arena) : ICommandHandler
{
    public string Name => "退出比武场";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await arena.LeaveArenaAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ArenaChallengeHandler(IArenaService arena) : ICommandHandler
{
    public string Name => "挑战";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!long.TryParse(context.Args.FirstOrDefault(), out var uid))
            return CommandResult.Reply("用法：【挑战#对方UID】（需先在比武场）");
        var (ok, reply) = await arena.ChallengePlayerAsync(context.Message.SenderWxId, uid, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ArenaHelpHandler(IArenaService arena) : ICommandHandler
{
    public string Name => "比武场";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await arena.ShowArenaHelpAsync(ct));
}
