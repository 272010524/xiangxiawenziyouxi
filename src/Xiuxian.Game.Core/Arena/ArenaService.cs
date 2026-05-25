using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Arena;
using Xiuxian.Game.Abstractions.Combat;
using Xiuxian.Game.Core.Cooldown;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Constitution;
using Xiuxian.Game.Core.Pvp;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Arena;

public sealed class ArenaService(
    XiuxianDbContext db,
    GameConfigStore config,
    ICooldownService cooldown,
    IRealtimeCombatService combat) : IArenaService
{
    public async Task<string> ShowArenaHelpAsync(CancellationToken cancellationToken = default)
    {
        var list = await ListArenaPlayersAsync(cancellationToken);
        return $"""
            =====比武场=====
            入场费{config.Arena.EntryCostStones}灵石
            场内 @唯一昵称 发 A/技能名（同服昵称不重复）
            胜+100灵石；败方30秒后再入场
            【进入比武场】【退出比武场】
            -----场内玩家-----
            {list}
            """;
    }

    public async Task<string> ListArenaPlayersAsync(CancellationToken cancellationToken = default)
    {
        var list = await db.Players.AsNoTracking()
            .Where(p => p.InArena && !string.IsNullOrEmpty(p.NickName))
            .OrderBy(p => p.NickName)
            .Take(20)
            .Select(p => $"·{p.NickName} Lv.{p.Level}")
            .ToListAsync(cancellationToken);
        return list.Count == 0 ? "（场内暂无玩家）" : string.Join("\n", list);
    }

    public async Task<(bool Ok, string Reply)> EnterArenaAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var flags = PlayerFlagsHelper.Load(p);
        if (flags.ArenaRespawnUntil is { } until && until > DateTimeOffset.UtcNow)
        {
            var sec = (int)(until - DateTimeOffset.UtcNow).TotalSeconds;
            return (false, $"❌复活CD中,剩余进入倒计时:{sec}秒");
        }
        if (p.InArena) return (false, "已在比武场中");
        if (!string.IsNullOrEmpty(p.AfkType)) return (false, "请先结束挂机");
        if (p.SpiritStones < config.Arena.EntryCostStones)
            return (false, $"需要灵石×{config.Arena.EntryCostStones}");
        p.SpiritStones -= config.Arena.EntryCostStones;
        p.InArena = true;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🎟消耗{config.Arena.EntryCostStones}灵石,成功进入比武场");
    }

    public async Task<(bool Ok, string Reply)> LeaveArenaAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (!p.InArena) return (false, "不在比武场");
        p.InArena = false;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, "已退出比武场。");
    }

    public async Task<(bool Ok, string Reply)> ChallengePlayerAsync(string wxId, long targetPlayerId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (!p.InArena) return (false, "请先【进入比武场】");
        var target = await db.Players.FirstOrDefaultAsync(x => x.Id == targetPlayerId, cancellationToken);
        if (target is null) return (false, "对手不存在");
        if (target.WxId == wxId) return (false, "不能挑战自己");
        if (!target.InArena) return (false, "对方不在比武场");
        var (cdOk, cdErr) = cooldown.TryUse(p, "arena", config.Cooldowns.ArenaChallengeSeconds);
        if (!cdOk) return (false, cdErr ?? "挑战冷却中");
        await db.SaveChangesAsync(cancellationToken);
        var nick = target.NickName ?? target.Id.ToString();
        return await combat.StartArenaFightAsync(wxId, nick, cancellationToken);
    }
}
