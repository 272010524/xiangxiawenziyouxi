using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Partner;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class PartnerChineseHandler(IPartnerService partner) : ICommandHandler
{
    public string Name => "结缘";
    public IEnumerable<string> Aliases => ["道侣", "我的结缘", "我的道侣"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await partner.ShowPartnerAsync(context.Message.SenderWxId, ct));
}

public sealed class RequestPartnerChineseHandler(IPartnerService partner) : ICommandHandler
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
        var (_, reply) = await partner.RequestPartnerAsync(context.Message.SenderWxId, uid, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class AcceptPartnerChineseHandler(IPartnerService partner) : ICommandHandler
{
    public string Name => "同意结缘";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (_, reply) = await partner.AcceptPartnerAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class DualCultivateChineseHandler(IPartnerService partner) : ICommandHandler
{
    public string Name => "双修";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (_, reply) = await partner.DualCultivateAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class BreakPartnerChineseHandler(IPartnerService partner) : ICommandHandler
{
    public string Name => "解除结缘";
    public IEnumerable<string> Aliases => ["解除姻缘"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (_, reply) = await partner.BreakPartnerAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}
