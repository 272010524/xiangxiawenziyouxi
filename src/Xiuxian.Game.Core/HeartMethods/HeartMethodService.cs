using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.HeartMethods;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.HeartMethods;

public sealed class HeartMethodService(XiuxianDbContext db, GameConfigStore config) : IHeartMethodService
{
    public async Task<string> ShowHeartMethodsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var state = HeartMethodStateHelper.LoadState(p);
        var lines = config.HeartMethods.Methods.Select(m =>
        {
            var lv = state.Levels.GetValueOrDefault(m.Key);
            var cap = HeartMethodStateHelper.GetCap(p, m, config.HeartMethods);
            return $"·{m.Name} Lv.{lv}/{cap}";
        });
        var (hp, atk, def, cult) = HeartMethodStateHelper.SumBonuses(p, config);
        return $"""
            =====🧙心法🧙=====
            💡感悟：{p.Insight}
            加成：🩸{hp} 🗡{atk} 🛡{def} 打坐感悟+{(int)(cult * 100)}%
            {string.Join("\n", lines)}
            =================
            【升级心法#key】【突破心法#key】
            【感悟转化#数量】【兑换心法真解#批数】
            key: changsheng/kaichuan/ziyou/wushang/guanxiang
            """;
    }

    public async Task<(bool Ok, string Reply)> UpgradeAsync(string wxId, string methodKey, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var def = FindMethod(methodKey);
        if (def is null) return (false, "心法不存在");
        var state = HeartMethodStateHelper.LoadState(p);
        var lv = state.Levels.GetValueOrDefault(def.Key);
        var cap = HeartMethodStateHelper.GetCap(p, def, config.HeartMethods);
        if (lv >= cap) return (false, $"已达等级上限 {lv}/{cap}，可【突破心法#{def.Key}】");
        var needInsight = def.BaseInsightCost * (lv + 1);
        if (p.Insight < needInsight) return (false, $"感悟不足 {p.Insight}/{needInsight}");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var needScrolls = def.ScrollsPerLevel;
        if (InventoryHelper.Get(inv, config.HeartMethods.ScrollItem) < needScrolls)
            return (false, $"需要{config.GetItemName(config.HeartMethods.ScrollItem)}×{needScrolls}");
        p.Insight -= needInsight;
        inv[config.HeartMethods.ScrollItem] = InventoryHelper.Get(inv, config.HeartMethods.ScrollItem) - needScrolls;
        if (inv[config.HeartMethods.ScrollItem] <= 0) inv.Remove(config.HeartMethods.ScrollItem);
        state.Levels[def.Key] = lv + 1;
        HeartMethodStateHelper.SaveState(p, state);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"📖【{def.Name}】升至 Lv.{lv + 1}（-{needInsight}感悟）");
    }

    public async Task<(bool Ok, string Reply)> BreakthroughAsync(string wxId, string methodKey, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var def = FindMethod(methodKey);
        if (def is null) return (false, "心法不存在");
        var state = HeartMethodStateHelper.LoadState(p);
        var cap = HeartMethodStateHelper.GetCap(p, def, config.HeartMethods);
        if (cap >= config.HeartMethods.AbsoluteMaxLevel)
            return (false, $"【{def.Name}】上限已达 {config.HeartMethods.AbsoluteMaxLevel}");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var item = config.HeartMethods.BreakthroughItem;
        if (InventoryHelper.Get(inv, item) < 1)
            return (false, $"需要{config.GetItemName(item)}×1");
        inv[item] = InventoryHelper.Get(inv, item) - 1;
        if (inv[item] <= 0) inv.Remove(item);
        var newCap = Math.Min(config.HeartMethods.AbsoluteMaxLevel, cap + config.HeartMethods.BreakthroughCapGain);
        state.Caps[def.Key] = newCap;
        HeartMethodStateHelper.SaveState(p, state);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"✨【{def.Name}】等级上限 {cap}→{newCap}");
    }

    public async Task<(bool Ok, string Reply)> ExchangeScrollsAsync(string wxId, int batches, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (batches < 1) return (false, "批数至少为 1");
        var cost = config.HeartMethods.ExchangeScrollCost * batches;
        var yield = config.HeartMethods.ExchangeScrollYield * batches;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (InventoryHelper.Get(inv, config.HeartMethods.ScrollItem) < cost)
            return (false, $"需要{config.GetItemName(config.HeartMethods.ScrollItem)}×{cost}");
        inv[config.HeartMethods.ScrollItem] = InventoryHelper.Get(inv, config.HeartMethods.ScrollItem) - cost;
        if (inv[config.HeartMethods.ScrollItem] <= 0) inv.Remove(config.HeartMethods.ScrollItem);
        InventoryHelper.Add(inv, config.HeartMethods.BreakthroughItem, yield);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"📜兑换{config.GetItemName(config.HeartMethods.BreakthroughItem)}×{yield}");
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

    private HeartMethodDef? FindMethod(string methodKey) =>
        config.HeartMethods.Methods.FirstOrDefault(m =>
            m.Key.Equals(methodKey, StringComparison.OrdinalIgnoreCase) || m.Name == methodKey);
}
