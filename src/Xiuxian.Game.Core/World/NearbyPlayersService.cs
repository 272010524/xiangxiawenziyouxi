using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Combat;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.World;

public interface INearbyPlayersService
{
    Task<string> ListNearbyAsync(string wxId, int page, CancellationToken ct = default);
    Task<(bool Ok, string Reply)> StartRaidAsync(string wxId, long targetUid, CancellationToken ct = default);
}

public sealed class NearbyPlayersService(
    XiuxianDbContext db,
    IRealtimeCombatService combat) : INearbyPlayersService
{
    public async Task<string> ListNearbyAsync(string wxId, int page, CancellationToken ct = default)
    {
        var me = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (me is null) return ZhengfaTexts.NeedRegister;
        var list = await db.Players.AsNoTracking()
            .Where(p => p.WxId != wxId && p.CurrentMapId == me.CurrentMapId && !string.IsNullOrEmpty(p.AfkType))
            .OrderByDescending(p => p.RedName)
            .ThenByDescending(p => p.Level)
            .Take(50)
            .ToListAsync(ct);
        if (list.Count == 0)
            return "====🧙附近玩家🧙====\n当前地图暂无历练/挖矿/采药中的玩家。";
        const int per = 8;
        page = Math.Max(1, page);
        var slice = list.Skip((page - 1) * per).Take(per).ToList();
        var lines = slice.Select(p =>
        {
            var red = p.RedName >= 100 ? "红名玩家" : "";
            return $"""
                🆔{p.Id} {red}
                👤{p.NickName ?? "无名"} 凡·{p.RealmName} Lv.{p.Level}
                ------------------
                """;
        });
        return $"""
            ====🧙附近玩家🧙====
            {string.Join("\n", lines)}
            ===============
            【附近玩家#{page + 1}】翻页
            【突袭#UID】对玩家发起突袭
            """;
    }

    public async Task<(bool Ok, string Reply)> StartRaidAsync(string wxId, long targetUid, CancellationToken ct = default)
    {
        var me = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (me is null) return (false, ZhengfaTexts.NeedRegister);
        var target = await db.Players.FirstOrDefaultAsync(x => x.Id == targetUid, ct);
        if (target is null) return (false, "目标不存在");
        if (target.WxId == wxId) return (false, "不能突袭自己");
        if (me.CurrentMapId != target.CurrentMapId)
            return (false, "不在同一地图");
        if (string.IsNullOrEmpty(me.AfkType) && string.IsNullOrEmpty(target.AfkType))
            return (false, "需在历练/挖矿/采药地图中");
        var flags = PlayerFlagsHelper.Load(target);
        if (flags.TruceUntil is { } until && until > DateTimeOffset.UtcNow)
            return (false, $"对方免战中，{until.LocalDateTime:HH:mm}前无法突袭");
        return await combat.StartRaidFightAsync(wxId, targetUid, ct);
    }
}
