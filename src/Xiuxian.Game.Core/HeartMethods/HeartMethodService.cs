using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.HeartMethods;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.HeartMethods;

public sealed class HeartMethodService(XiuxianDbContext db, GameConfigStore config) : IHeartMethodService
{
    public async Task<string> ShowHeartMethodsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var levels = HeartMethodStateHelper.LoadLevels(p);
        var lines = config.HeartMethods.Methods.Select(m =>
        {
            var lv = levels.GetValueOrDefault(m.Key);
            return $"·{m.Name} Lv.{lv}/{m.MaxLevel}";
        });
        var (hp, atk, def, cult) = HeartMethodStateHelper.SumBonuses(p, config);
        return $"""
            =====🧙心法🧙=====
            💡感悟：{p.Insight}
            加成：🩸{hp} 🗡{atk} 🛡{def} 挂机修为+{(int)(cult * 100)}%
            {string.Join("\n", lines)}
            =================
            【升级心法#拼音key】如升级心法#kaichuan
            【感悟转化#数量】修为→感悟（耗灵晶）
            key: kaichuan/ziyou/wushang/guanxiang
            """;
    }

    public async Task<(bool Ok, string Reply)> UpgradeAsync(string wxId, string methodKey, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var def = config.HeartMethods.Methods.FirstOrDefault(m =>
            m.Key.Equals(methodKey, StringComparison.OrdinalIgnoreCase) || m.Name == methodKey);
        if (def is null) return (false, "心法不存在");
        var levels = HeartMethodStateHelper.LoadLevels(p);
        var lv = levels.GetValueOrDefault(def.Key);
        if (lv >= def.MaxLevel) return (false, "已达最高等级");
        var needInsight = def.BaseInsightCost * (lv + 1);
        if (p.Insight < needInsight) return (false, $"感悟不足 {p.Insight}/{needInsight}");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var needScrolls = def.ScrollsPerLevel;
        if (InventoryHelper.Get(inv, config.HeartMethods.ScrollItem) < needScrolls)
            return (false, $"需要{config.GetItemName(config.HeartMethods.ScrollItem)}×{needScrolls}");
        p.Insight -= needInsight;
        inv[config.HeartMethods.ScrollItem] = InventoryHelper.Get(inv, config.HeartMethods.ScrollItem) - needScrolls;
        if (inv[config.HeartMethods.ScrollItem] <= 0) inv.Remove(config.HeartMethods.ScrollItem);
        levels[def.Key] = lv + 1;
        HeartMethodStateHelper.SaveLevels(p, levels);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"📖【{def.Name}】升至 Lv.{lv + 1}（-{needInsight}感悟）");
    }

    public async Task<(bool Ok, string Reply)> ConvertCultivationAsync(string wxId, long amount, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (amount < config.HeartMethods.ConvertMin || amount > config.HeartMethods.ConvertMax)
            return (false, $"转化范围 {config.HeartMethods.ConvertMin}-{config.HeartMethods.ConvertMax}");
        if (p.Cultivation < amount) return (false, "修为不足");
        if (p.SpiritCrystals < config.HeartMethods.ConvertCrystalCost)
            return (false, $"需要灵晶×{config.HeartMethods.ConvertCrystalCost}");
        p.Cultivation -= amount;
        p.Insight += amount;
        p.SpiritCrystals -= config.HeartMethods.ConvertCrystalCost;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"💡感悟+{amount}（-{amount}修为，-{config.HeartMethods.ConvertCrystalCost}灵晶）");
    }
}
