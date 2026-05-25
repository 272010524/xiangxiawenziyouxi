using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Core.World;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class NearbyPlayersHandler(INearbyPlayersService nearby) : ICommandHandler
{
    public string Name => "附近玩家";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        var page = 1;
        if (context.Args.Count > 0 && int.TryParse(context.Args[0], out var p)) page = p;
        return CommandResult.Reply(await nearby.ListNearbyAsync(context.Message.SenderWxId, page, ct));
    }
}

public sealed class RaidPlayerHandler(INearbyPlayersService nearby) : ICommandHandler
{
    public string Name => "突袭";
    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken ct)
    {
        if (!long.TryParse(context.Args.FirstOrDefault(), out var uid))
            return CommandResult.Reply("用法：【突袭#对方UID】");
        var (ok, reply) = await nearby.StartRaidAsync(context.Message.SenderWxId, uid, ct);
        return CommandResult.Reply(reply);
    }
}
