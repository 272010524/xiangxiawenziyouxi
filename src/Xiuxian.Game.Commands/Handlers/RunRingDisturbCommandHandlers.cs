using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.RunRing;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class DisturbPlayerHandler(IRunRingService runRing) : ICommandHandler
{
    public string Name => "干扰";
    public IEnumerable<string> Aliases => ["干扰#玩家", "干扰@玩家"];
    public async Task<CommandResult> HandleAsync(CommandContext ctx, CancellationToken ct)
    {
        var target = ctx.Args.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(target))
        {
            var hash = ctx.CommandName.IndexOf('#');
            if (hash < 0) hash = ctx.CommandName.IndexOf('@');
            if (hash >= 0) target = ctx.CommandName[(hash + 1)..];
        }
        var (ok, reply) = await runRing.RecordDisturbAsync(ctx.Message.SenderWxId, target, ct);
        return CommandResult.Reply(reply);
    }
}
