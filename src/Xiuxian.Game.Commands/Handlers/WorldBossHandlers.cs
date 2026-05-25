using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.World;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class WorldBossStatusHandler(IWorldBossService boss) : ICommandHandler
{
    public string Name => "世界BOSS";
    public IEnumerable<string> Aliases => ["世界征伐", "世界boss"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct) =>
        CommandResult.Reply(await boss.ShowStatusAsync(ct));
}

public sealed class WorldBossAttackHandler(IWorldBossService boss) : ICommandHandler
{
    public string Name => "讨伐世界BOSS";
    public IEnumerable<string> Aliases => ["讨伐世界boss", "攻击世界BOSS"];
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var (ok, reply) = await boss.AttackAsync(context.Message.SenderWxId, ct);
        return CommandResult.Reply(reply);
    }
}
