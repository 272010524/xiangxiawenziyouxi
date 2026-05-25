using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.RunRing;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class RunRingRaidHandler(IRunRingRaidService raid) : ICommandHandler
{
    public string Name => "跑环讨伐";
    public IEnumerable<string> Aliases => ["讨伐", "跑环讨伐怪"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await raid.StartRaidAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}
