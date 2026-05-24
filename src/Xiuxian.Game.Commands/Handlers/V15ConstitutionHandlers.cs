using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Constitution;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class ViewConstitutionHandler(IConstitutionService body) : ICommandHandler
{
    public string Name => "查看体质";
    public IEnumerable<string> Aliases => ["体质"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await body.ShowConstitutionAsync(context.Message.SenderWxId, ct));
}

public sealed class AwakenConstitutionHandler(IConstitutionService body) : ICommandHandler
{
    public string Name => "觉醒体质";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var key = context.Args.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key)) return CommandResult.Reply("用法：【觉醒体质#key】");
        var (ok, reply) = await body.AwakenConstitutionAsync(context.Message.SenderWxId, key, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class SwitchConstitutionHandler(IConstitutionService body) : ICommandHandler
{
    public string Name => "切换体质";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var key = context.Args.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key)) return CommandResult.Reply("用法：【切换体质#key】");
        var (ok, reply) = await body.SwitchConstitutionAsync(context.Message.SenderWxId, key, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class DomainOnHandler(IConstitutionService body) : ICommandHandler
{
    public string Name => "领域开";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await body.SetDomainAsync(context.Message.SenderWxId, true, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class DomainOffHandler(IConstitutionService body) : ICommandHandler
{
    public string Name => "领域关";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await body.SetDomainAsync(context.Message.SenderWxId, false, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class UpgradeDomainHandler(IConstitutionService body) : ICommandHandler
{
    public string Name => "升级领域";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await body.UpgradeDomainAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class LearnDivineSkillHandler(IConstitutionService body) : ICommandHandler
{
    public string Name => "领悟神技";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var key = context.Args.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key)) return CommandResult.Reply("用法：【领悟神技#key】");
        var (ok, reply) = await body.LearnDivineSkillAsync(context.Message.SenderWxId, key, ct);
        return CommandResult.Reply(reply);
    }
}
