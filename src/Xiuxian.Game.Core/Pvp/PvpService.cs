using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Pvp;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Pvp;

public sealed class PvpService(XiuxianDbContext db) : IPvpService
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

    /// <summary>供后续 PK 指令调用：击杀增加红名</summary>
    public static void AddRedNameOnKill(Infrastructure.Data.Entities.PlayerEntity killer, int amount = 100) =>
        killer.RedName += amount;
}
