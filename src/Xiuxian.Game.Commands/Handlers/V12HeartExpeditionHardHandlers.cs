using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Expedition;
using Xiuxian.Game.Abstractions.HardDungeons;
using Xiuxian.Game.Abstractions.HeartMethods;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class BreakthroughHeartMethodHandler(IHeartMethodService heart) : ICommandHandler
{
    public string Name => "突破心法";
    public IEnumerable<string> Aliases =>
        ["突破长生经", "突破生命心法", "突破攻击心法", "突破防御心法"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var key = context.Args.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(key) && context.CommandName.StartsWith("突破"))
            key = context.CommandName["突破".Length..];
        if (string.IsNullOrWhiteSpace(key))
            return CommandResult.Reply("用法：【突破心法#名字】如【突破长生经】");
        var (ok, reply) = await heart.BreakthroughAsync(context.Message.SenderWxId, key, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ExchangeHeartScrollHandler(IHeartMethodService heart) : ICommandHandler
{
    public string Name => "兑换心法真解";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!int.TryParse(context.Args.FirstOrDefault(), out var batches) || batches < 1)
            batches = 1;
        var (ok, reply) = await heart.ExchangeScrollsAsync(context.Message.SenderWxId, batches, ct);
        return CommandResult.Reply(reply);
    }
}

public sealed class ExpeditionPartyHandler(IExpeditionService exp) : ICommandHandler
{
    public string Name => "征伐队伍";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await exp.ShowExpeditionPartyAsync(context.Message.SenderWxId, ct));
}

public sealed class HardDungeonFightHandler(IHardDungeonService hard) : ICommandHandler
{
    public string Name => "困难副本挑战";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await hard.FightRoundAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}
