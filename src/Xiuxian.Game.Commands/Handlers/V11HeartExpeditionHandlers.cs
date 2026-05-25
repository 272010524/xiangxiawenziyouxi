using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Expedition;
using Xiuxian.Game.Abstractions.HeartMethods;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class HeartMethodMenuHandler(IHeartMethodService heart) : ICommandHandler
{
    public string Name => "心法";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await heart.ShowHeartMethodsAsync(context.Message.SenderWxId, ct));
}

public sealed class UpgradeHeartMethodHandler(IHeartMethodService heart) : ICommandHandler
{
    public string Name => "升级心法";
    public IEnumerable<string> Aliases =>
        ["升级长生经", "升级生命心法", "升级攻击心法", "升级防御心法"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var key = context.Args.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key) && context.CommandName.StartsWith("升级"))
            key = context.CommandName["升级".Length..];
        if (string.IsNullOrWhiteSpace(key))
            return CommandResult.Reply("用法：【升级心法#名字】如【升级攻击心法】");
        var (ok, reply) = await heart.UpgradeAsync(context.Message.SenderWxId, key, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ConvertInsightHandler(IHeartMethodService heart) : ICommandHandler
{
    public string Name => "感悟转化";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!long.TryParse(context.Args.FirstOrDefault(), out var amount))
            return CommandResult.Reply("用法：【感悟转化#修为数量】");
        var (ok, reply) = await heart.ConvertCultivationAsync(context.Message.SenderWxId, amount, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class UseExpeditionTokenHandler(IExpeditionService exp) : ICommandHandler
{
    public string Name => "使用征伐令";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await exp.UseExpeditionTokenAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}
