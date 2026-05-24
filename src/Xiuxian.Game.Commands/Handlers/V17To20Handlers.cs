using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Equipment;
using Xiuxian.Game.Abstractions.Mentorship;
using Xiuxian.Game.Abstractions.Social;
using Xiuxian.Game.Abstractions.Xianqi;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class MentorshipMenuHandler(IMentorshipService m) : ICommandHandler
{
    public string Name => "师徒";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await m.ShowMentorshipAsync(context.Message.SenderWxId, ct));
}

public sealed class RequestMasterHandler(IMentorshipService m) : ICommandHandler
{
    public string Name => "拜师";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!long.TryParse(context.Args.FirstOrDefault(), out var uid))
            return CommandResult.Reply("用法：【拜师#师父UID】");
        var (ok, reply) = await m.RequestApprenticeAsync(context.Message.SenderWxId, uid, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class AcceptDiscipleHandler(IMentorshipService m) : ICommandHandler
{
    public string Name => "同意收徒";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!long.TryParse(context.Args.FirstOrDefault(), out var uid))
            return CommandResult.Reply("用法：【同意收徒#徒弟UID】");
        var (ok, reply) = await m.AcceptApprenticeAsync(context.Message.SenderWxId, uid, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class GraduateHandler(IMentorshipService m) : ICommandHandler
{
    public string Name => "出师";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await m.GraduateAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class UseDelayTokenHandler(ISocialExtendService social) : ICommandHandler
{
    public string Name => "使用延时令";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await social.UseDelayTokenAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class RefineWeaponHandler(IEquipmentRefineService eq) : ICommandHandler
{
    public string Name => "洗练";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await eq.RefineWeaponAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class AffixArmorHandler(IEquipmentRefineService eq) : ICommandHandler
{
    public string Name => "附灵";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await eq.AffixArmorAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ClaimXianqiHandler(IXianqiService xianqi) : ICommandHandler
{
    public string Name => "领取仙气";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await xianqi.ClaimDailyXianqiAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class NobilityListHandler(ISocialExtendService social) : ICommandHandler
{
    public string Name => "贵族列表";
    public IEnumerable<string> Aliases => ["贵族"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await social.ShowNobilityListAsync(ct));
}

public sealed class BuyNobilityHandler(ISocialExtendService social) : ICommandHandler
{
    public string Name => "购买贵族";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var key = context.Args.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key)) return CommandResult.Reply("用法：【购买贵族#baron】");
        var (ok, reply) = await social.BuyNobilityAsync(context.Message.SenderWxId, key, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class MarryHandler(ISocialExtendService social) : ICommandHandler
{
    public string Name => "结婚";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!long.TryParse(context.Args.FirstOrDefault(), out var uid))
            return CommandResult.Reply("用法：【结婚#对方UID】");
        var (ok, reply) = await social.MarryAsync(context.Message.SenderWxId, uid, ct);
        return CommandResult.Reply(reply);
    }
}
