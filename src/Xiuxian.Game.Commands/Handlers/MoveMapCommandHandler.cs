using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Abstractions.Players;
using Xiuxian.Game.Content;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class MoveMapCommandHandler(IPlayerService players, GameConfigStore config) : ICommandHandler
{
    public string Name => "移动地图";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        if (context.Args.Count == 0 || !int.TryParse(context.Args[0], out var mapId))
            return CommandResult.Reply("用法：【移动地图#编号】");

        var ok = await players.MoveMapAsync(context.Message.SenderWxId, mapId, cancellationToken);
        if (!ok) return CommandResult.Reply("移动失败：未注册、地图不存在或等级不足。");

        var map = config.Maps.Maps.FirstOrDefault(m => m.Id == mapId);
        return CommandResult.Reply($"🆗已移动至【{map?.Name ?? mapId.ToString()}】，可发送【历练】开始挂机。");
    }
}
