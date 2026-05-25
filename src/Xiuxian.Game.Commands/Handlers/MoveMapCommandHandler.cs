using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Core.Cooldown;
using Xiuxian.Game.Abstractions.Players;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Commands.Handlers;

public sealed class MoveMapCommandHandler(
    XiuxianDbContext db,
    GameConfigStore config,
    ICooldownService cooldown) : ICommandHandler
{
    public string Name => "移动地图";

    public async Task<CommandResult> HandleAsync(CommandContext context, CancellationToken cancellationToken)
    {
        if (context.Args.Count == 0 || !int.TryParse(context.Args[0], out var mapId))
            return CommandResult.Reply("用法：【移动地图#编号】");

        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == context.Message.SenderWxId, cancellationToken);
        if (p is null) return CommandResult.Reply(ZhengfaTexts.NeedRegister);
        if (p.RedName > 1000)
            return CommandResult.Reply($"❌拥有红名值时无法移动地图\n当前红名值:{p.RedName}\n每分钟自动扣除2点\n【使用赦免令】每个扣除120点");
        var remain = cooldown.GetRemaining(p, "moveMap", config.Cooldowns.MoveMapSeconds);
        if (remain is { } r && r > TimeSpan.Zero)
            return CommandResult.Reply($"移动冷却中，请 {(int)r.TotalSeconds} 秒后再试。");

        var map = config.Maps.Maps.FirstOrDefault(m => m.Id == mapId);
        if (map is null) return CommandResult.Reply("地图不存在。");
        if (p.Level < map.UnlockLevel) return CommandResult.Reply($"等级不足，需要 Lv.{map.UnlockLevel}。");
        if (map.Id > p.MaxMapUnlocked) return CommandResult.Reply("尚未解锁该地图，请先推进前置地图。");

        var (cdOk, cdErr) = cooldown.TryUse(p, "moveMap", config.Cooldowns.MoveMapSeconds);
        if (!cdOk) return CommandResult.Reply(cdErr ?? "移动冷却中");
        p.CurrentMapId = mapId;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return CommandResult.Reply(ZhengfaNarratives.MoveMap(map.Name, map.Recommend) + "\n👣【附近玩家】查看同图征伐者");
    }
}
