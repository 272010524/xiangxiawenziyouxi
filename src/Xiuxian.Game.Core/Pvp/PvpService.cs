using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Core.Cooldown;
using Xiuxian.Game.Abstractions.Combat;
using Xiuxian.Game.Abstractions.Pvp;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Pvp;

public sealed class PvpService(
    XiuxianDbContext db,
    GameConfigStore config,
    ICooldownService cooldown,
    IRealtimeCombatService combat) : IPvpService
{
    public async Task<string> QueryRedNamesAsync(CancellationToken cancellationToken = default)
    {
        var list = await db.Players.AsNoTracking()
            .Where(p => p.RedName >= 500 && !string.IsNullOrEmpty(p.AfkType))
            .OrderByDescending(p => p.RedName)
            .Take(15)
            .ToListAsync(cancellationToken);
        if (list.Count == 0)
            return "=====查红名=====\n当前历练/采药/挖矿地图无红名≥500玩家。";
        var lines = list.Select(p =>
            $"UID{p.Id} {p.NickName ?? "无名"} 红名{p.RedName} 地图{p.CurrentMapId} [{p.AfkType}]");
        return $"=====查红名（红名≥500）=====\n{string.Join("\n", lines)}";
    }

    public async Task<(bool Ok, string Reply)> CheckMyRedNameAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var drop = p.RedName switch
        {
            >= 500 => "被击杀掉落约20%灵石",
            >= 100 => "被击杀掉落约10%灵石",
            > 0 => "被击杀掉落1%灵石",
            _ => "清白修士"
        };
        return (true, $"🔴红名值：{p.RedName}\n{drop}\n洞府内安全，历练/采药/挖矿地图可被查红名。");
    }

    public async Task<(bool Ok, string Reply)> UsePardonAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (InventoryHelper.Get(inv, "shemianling") < 1)
            return (false, "需要赦免令×1");
        inv["shemianling"] = InventoryHelper.Get(inv, "shemianling") - 1;
        if (inv["shemianling"] <= 0) inv.Remove("shemianling");
        InventoryHelper.Save(p, inv);
        p.RedName = Math.Max(0, p.RedName - 100);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"使用赦免令，红名-100，当前{p.RedName}");
    }

    public async Task<(bool Ok, string Reply)> WildernessPkAsync(
        string wxId, long targetUid, CancellationToken cancellationToken = default)
    {
        var attacker = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (attacker is null) return (false, "请先【注册】");
        if (targetUid <= 0) return (false, "用法：【野外PK#对方UID】");
        var target = await db.Players.FirstOrDefaultAsync(x => x.Id == targetUid, cancellationToken);
        if (target is null) return (false, "目标不存在");
        if (target.WxId == wxId) return (false, "不能攻击自己");

        var (cdOk, cdErr) = cooldown.TryUse(attacker, "wildernessPk", config.Cooldowns.WildernessPkSeconds);
        if (!cdOk) return (false, cdErr ?? "野外PK冷却中");

        if (attacker.CurrentMapId != target.CurrentMapId)
            return (false, "需与目标在同一地图（对方【移动地图】或你移动至同图）");
        if (string.IsNullOrEmpty(attacker.AfkType) && string.IsNullOrEmpty(target.AfkType))
            return (false, "野外PK需在历练/挖矿/采药等野外状态中（至少一方在挂机）");

        attacker.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return await combat.StartWildernessPkFightAsync(wxId, targetUid, cancellationToken);
    }

    public static void AddRedNameOnKill(Infrastructure.Data.Entities.PlayerEntity killer, int amount = 100) =>
        killer.RedName += amount;
}
