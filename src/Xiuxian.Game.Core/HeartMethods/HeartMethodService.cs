using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.HeartMethods;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.HeartMethods;

public sealed class HeartMethodService(XiuxianDbContext db, GameConfigStore config) : IHeartMethodService
{
    private static readonly Dictionary<string, string> DisplayNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["changsheng"] = "长生经",
        ["kaichuan"] = "生命心法",
        ["ziyou"] = "攻击心法",
        ["wushang"] = "防御心法",
        ["guanxiang"] = "神魔观想法"
    };

    public async Task<string> ShowHeartMethodsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var state = HeartMethodStateHelper.LoadState(p);
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var scrolls = InventoryHelper.Get(inv, config.HeartMethods.ScrollItem);
        var blocks = new List<string>();
        foreach (var m in config.HeartMethods.Methods.Where(x => x.Key != "guanxiang"))
        {
            var lv = state.Levels.GetValueOrDefault(m.Key);
            var cap = HeartMethodStateHelper.GetCap(p, m, config.HeartMethods);
            var name = DisplayNames.GetValueOrDefault(m.Key, m.Name);
            var hp = m.HpPerLevel * lv;
            var atk = m.AtkPerLevel * lv;
            var def = m.DefPerLevel * lv;
            var cultPct = m.AfkCultBonusPerLevel * lv * 100;
            var needInsight = m.BaseInsightCost * (lv + 1);
            var needStones = needInsight / 50;
            var costLine = m.Key == "ziyou"
                ? $"升级所需灵晶：{Math.Max(1, needInsight / 100000)}"
                : $"升级所需灵石：{needStones}";
            blocks.Add($"""
                ===📙{name}  {lv}/{cap}📙===
                生命：{hp}  攻击：{atk} 防御：{def}
                挂机修为加成：{cultPct:F1}%
                升级所需感悟：{needInsight}
                {costLine}
                """);
        }
        return $"""
            {string.Join("\n", blocks)}
            ===📜🌟心法卷轴🌟📜===
            感悟：{p.Insight}
            心法残卷：{scrolls}个
            ====================
            【突破心法名字】提升心法上限
            【升级心法名字】提升心法等级
            【感悟转化#数量】修为转感悟（每次耗{config.HeartMethods.ConvertCrystalCost}灵晶）
            """;
    }

    public async Task<(bool Ok, string Reply)> UpgradeAsync(string wxId, string methodKey, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var def = FindMethod(methodKey);
        if (def is null) return (false, "心法不存在");
        var display = DisplayNames.GetValueOrDefault(def.Key, def.Name);
        var state = HeartMethodStateHelper.LoadState(p);
        var lv = state.Levels.GetValueOrDefault(def.Key);
        var cap = HeartMethodStateHelper.GetCap(p, def, config.HeartMethods);
        if (lv >= cap) return (false, $"已达等级上限 {lv}/{cap}，可【突破{display}】");
        var needInsight = def.BaseInsightCost * (lv + 1);
        if (p.Insight < needInsight)
            return (false, $"{display}升级失败,感悟不足");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var needScrolls = def.ScrollsPerLevel;
        if (InventoryHelper.Get(inv, config.HeartMethods.ScrollItem) < needScrolls)
            return (false, $"{display}升级失败,心法残卷不足");
        if (def.Key == "ziyou")
        {
            var needCrystal = Math.Max(1, needInsight / 100000);
            if (p.SpiritCrystals < needCrystal)
                return (false, $"{display}升级失败,灵晶不足");
            p.SpiritCrystals -= needCrystal;
        }
        else
        {
            var needStones = needInsight / 50;
            if (p.SpiritStones < needStones)
                return (false, $"{display}升级失败,灵石不足");
            p.SpiritStones -= needStones;
        }
        p.Insight -= needInsight;
        inv[config.HeartMethods.ScrollItem] = InventoryHelper.Get(inv, config.HeartMethods.ScrollItem) - needScrolls;
        if (inv[config.HeartMethods.ScrollItem] <= 0) inv.Remove(config.HeartMethods.ScrollItem);
        state.Levels[def.Key] = lv + 1;
        HeartMethodStateHelper.SaveState(p, state);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🆗{display}升级成功\n📙{display}等级:{lv + 1}");
    }

    public async Task<(bool Ok, string Reply)> BreakthroughAsync(string wxId, string methodKey, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var def = FindMethod(methodKey);
        if (def is null) return (false, "心法不存在");
        var display = DisplayNames.GetValueOrDefault(def.Key, def.Name);
        var state = HeartMethodStateHelper.LoadState(p);
        var cap = HeartMethodStateHelper.GetCap(p, def, config.HeartMethods);
        if (cap >= config.HeartMethods.AbsoluteMaxLevel)
            return (false, $"【{display}】上限已达 {config.HeartMethods.AbsoluteMaxLevel}");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var needScrolls = 800;
        if (InventoryHelper.Get(inv, config.HeartMethods.ScrollItem) < needScrolls)
            return (false, $"❌升级失败,心法残卷不足\n本次突破需要心法残卷×{needScrolls}");
        inv[config.HeartMethods.ScrollItem] = InventoryHelper.Get(inv, config.HeartMethods.ScrollItem) - needScrolls;
        if (inv[config.HeartMethods.ScrollItem] <= 0) inv.Remove(config.HeartMethods.ScrollItem);
        var newCap = Math.Min(config.HeartMethods.AbsoluteMaxLevel, cap + config.HeartMethods.BreakthroughCapGain);
        state.Caps[def.Key] = newCap;
        HeartMethodStateHelper.SaveState(p, state);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🆗突破成功!当前{display}上限为{newCap}级");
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
        return (true, $"""
            🆗成功转换感悟
            🆗灵晶-{config.HeartMethods.ConvertCrystalCost}
            🆗修为👉-{amount}
            🆗感悟👉+{amount}
            """);
    }

    private HeartMethodDef? FindMethod(string methodKey) =>
        config.HeartMethods.Methods.FirstOrDefault(m =>
            m.Key.Equals(methodKey, StringComparison.OrdinalIgnoreCase) ||
            m.Name == methodKey ||
            DisplayNames.GetValueOrDefault(m.Key, "") == methodKey);
}
