using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Kunlun;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Kunlun;

public sealed class KunlunService(XiuxianDbContext db, GameConfigStore config) : IKunlunService
{
    public async Task<string> ShowKunlunAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        if (p.Level < config.Kunlun.MinPlayerLevel)
            return $"需 Lv.{config.Kunlun.MinPlayerLevel} 方可进入昆仑山。";
        var shop = string.Join("\n", config.Kunlun.Exchange.Select(e =>
            $"{e.Id}.{e.Name} 🪶{e.Cost}"));
        return $"""
            =====🧙昆仑山🧙=====
            🪶贡献值：{p.KunlunFeathers}
            🗣仙界起源，灵气浓郁，91级后可修炼
            -----兑换-----
            {shop}
            =================
            【昆仑山捐献#倍数】100灵晶=10🪶
            【昆仑山兑换#编号】
            【修炼#小时】消耗灵晶快速修炼
            """;
    }

    public async Task<(bool Ok, string Reply)> DonateAsync(string wxId, int units, CancellationToken cancellationToken = default)
    {
        if (units < 1) return (false, "用法：【昆仑山捐献#倍数】1=100灵晶");
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.Level < config.Kunlun.MinPlayerLevel)
            return (false, $"需 Lv.{config.Kunlun.MinPlayerLevel}");
        var crystals = units * config.Kunlun.DonateCrystalsPer100;
        if (p.SpiritCrystals < crystals) return (false, $"灵晶不足{crystals}");
        p.SpiritCrystals -= crystals;
        p.KunlunFeathers += units * config.Kunlun.FeathersPer100Crystals;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🪶捐献{crystals}灵晶，贡献+{units * config.Kunlun.FeathersPer100Crystals}，当前{p.KunlunFeathers}🪶");
    }

    public async Task<(bool Ok, string Reply)> ExchangeAsync(string wxId, int itemId, int count, CancellationToken cancellationToken = default)
    {
        if (count < 1) count = 1;
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.Level < config.Kunlun.MinPlayerLevel)
            return (false, $"需 Lv.{config.Kunlun.MinPlayerLevel}");
        var item = config.Kunlun.Exchange.FirstOrDefault(x => x.Id == itemId);
        if (item is null) return (false, "兑换编号无效");
        var cost = item.Cost * count;
        if (p.KunlunFeathers < cost) return (false, $"贡献不足，需要🪶{cost}");
        p.KunlunFeathers -= cost;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        InventoryHelper.Add(inv, item.Item, item.Count * count);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🎁兑换【{item.Name}】×{item.Count * count}（-🪶{cost}）");
    }

    public async Task<(bool Ok, string Reply)> CultivateAsync(string wxId, int hours, CancellationToken cancellationToken = default)
    {
        if (hours < 1 || hours > 12) return (false, "修炼时长1-12小时");
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.Level < config.Kunlun.MinPlayerLevel)
            return (false, $"需 Lv.{config.Kunlun.MinPlayerLevel}");
        if (!string.IsNullOrEmpty(p.AfkType))
            return (false, $"请先结束【{p.AfkType}】");
        var totalCost = config.Kunlun.CultivateEntryCost +
                        config.Kunlun.CultivateCrystalPerHour * hours;
        if (p.SpiritCrystals < totalCost)
            return (false, $"需要灵晶×{totalCost}（入场{config.Kunlun.CultivateEntryCost}+每小时{config.Kunlun.CultivateCrystalPerHour}）");
        p.SpiritCrystals -= totalCost;
        var cult = config.Kunlun.CultivateCultivationPerHour * hours * Math.Max(1, p.Level / 30);
        p.Cultivation += cult;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🧘昆仑山修炼{hours}小时，修为+{cult}（-{totalCost}灵晶）");
    }
}
