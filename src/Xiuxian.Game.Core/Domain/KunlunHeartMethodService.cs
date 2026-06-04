using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Constitution;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Domain;

public sealed class KunlunHeartMethodService(XiuxianDbContext db, GameConfigStore config)
{
    public bool IsActive =>
        string.Equals(config.KunlunHeartMethodExtended.Status, "active", StringComparison.OrdinalIgnoreCase);

    public async Task<string> ShowAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return "请先【注册】";
        if (!IsActive) return "昆仑扩展心法未启用";
        var flags = PlayerFlagsHelper.Load(p);
        flags.KunlunHeartMethods ??= new KunlunExtendedHeartMethodState();
        var lines = config.KunlunHeartMethodExtended.Methods.Select(m =>
        {
            var lv = flags.KunlunHeartMethods.Levels.GetValueOrDefault(m.Key);
            return $"📙{m.DisplayName} {lv}/{m.MaxLevel}（解锁领域{m.UnlocksDomainLevel}级）";
        });
        return $"""
            =====📜昆仑心法📜=====
            {string.Join("\n", lines)}
            ====================
            【升级源初经】【升级神魔经】
            """;
    }

    public async Task<(bool Ok, string Reply)> UpgradeAsync(string wxId, string methodKey, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】");
        if (!IsActive) return (false, "昆仑扩展心法未启用");
        var def = config.KunlunHeartMethodExtended.Methods.FirstOrDefault(m =>
            string.Equals(m.Key, methodKey, StringComparison.OrdinalIgnoreCase)
            || string.Equals(m.DisplayName, methodKey, StringComparison.OrdinalIgnoreCase)
            || (methodKey is "源初" or "yuan" && m.Key == "yuan_chu_wu_shang")
            || (methodKey is "神魔" or "shen" && m.Key == "shen_mo_guan_xiang"));
        if (def is null) return (false, "心法不存在，可用【升级源初经】【升级神魔经】");
        var flags = PlayerFlagsHelper.Load(p);
        flags.KunlunHeartMethods ??= new KunlunExtendedHeartMethodState();
        var lv = flags.KunlunHeartMethods.Levels.GetValueOrDefault(def.Key);
        if (lv >= def.MaxLevel) return (false, $"{def.DisplayName}已满级");
        var next = lv + 1;
        var cost = ResolveCost(def, next);
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (p.Insight < cost.Insight) return (false, $"需要感悟×{cost.Insight}");
        if (p.SpiritCrystals < cost.SpiritCrystals) return (false, $"需要灵晶×{cost.SpiritCrystals}");
        if (InventoryHelper.Get(inv, "xinfa_canjuan") < cost.ScrollFragments)
            return (false, $"需要心法残卷×{cost.ScrollFragments}");
        if (InventoryHelper.Get(inv, "xinfa_zhenjie") < cost.Zhenjie)
            return (false, $"需要昆仑山心法真解×{cost.Zhenjie}");
        p.Insight -= cost.Insight;
        p.SpiritCrystals -= cost.SpiritCrystals;
        InventoryHelper.Add(inv, "xinfa_canjuan", -cost.ScrollFragments);
        InventoryHelper.Add(inv, "xinfa_zhenjie", -cost.Zhenjie);
        flags.KunlunHeartMethods.Levels[def.Key] = next;
        var constState = ConstitutionStateHelper.Load(p);
        if (def.UnlocksDomainLevel > constState.DomainLevel)
            constState.DomainLevel = def.UnlocksDomainLevel;
        PlayerFlagsHelper.Save(p, flags);
        ConstitutionStateHelper.Save(p, constState);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        var stats = KunlunHeartStatBonus(flags, def);
        return (true, $"✨{def.DisplayName}升至 Lv.{next}\n养成属性约 生命+{stats.Hp} 攻击+{stats.Atk} 防御+{stats.Def}");
    }

    public static (long Hp, long Atk, long Def, int SoulCap, int HpPct) SumBonuses(PlayerEntity p, GameConfigStore config)
    {
        if (!string.Equals(config.KunlunHeartMethodExtended.Status, "active", StringComparison.OrdinalIgnoreCase))
            return (0, 0, 0, 0, 0);
        var flags = PlayerFlagsHelper.Load(p);
        flags.KunlunHeartMethods ??= new KunlunExtendedHeartMethodState();
        long hp = 0, atk = 0, def = 0;
        var soul = 0;
        var hpPct = 0;
        foreach (var m in config.KunlunHeartMethodExtended.Methods)
        {
            var lv = flags.KunlunHeartMethods.Levels.GetValueOrDefault(m.Key);
            if (lv <= 0) continue;
            var ratio = Math.Min(1.0, lv / (double)m.MaxLevel);
            var c = m.CumulativeTo50;
            hp += (long)(c.Hp * ratio);
            atk += (long)(c.Attack * ratio);
            def += (long)(c.Defense * ratio);
            soul += (int)(c.SoulCapBonus * ratio);
            if (lv >= m.MaxLevel) hpPct += c.HpPercent;
        }
        return (hp, atk, def, soul, hpPct);
    }

    private static KunlunHeartLevelCostDef ResolveCost(KunlunExtendedHeartMethodDef def, int next)
    {
        var exact = def.LevelCosts.FirstOrDefault(c => c.ToLevel == next);
        if (exact is not null) return exact;
        var baseCost = def.Level1Upgrade;
        var zhenjie = next <= 3 ? 1 : next <= 6 ? 2 : 3;
        return new KunlunHeartLevelCostDef
        {
            ToLevel = next,
            Insight = baseCost.Insight * Math.Max(1, next),
            SpiritCrystals = baseCost.SpiritCrystals * Math.Max(1, next / 2),
            ScrollFragments = baseCost.ScrollFragments * Math.Max(1, next / 2),
            Zhenjie = zhenjie
        };
    }

    private static (long Hp, long Atk, long Def) KunlunHeartStatBonus(
        PlayerFlagsState flags, KunlunExtendedHeartMethodDef def)
    {
        var lv = flags.KunlunHeartMethods!.Levels.GetValueOrDefault(def.Key);
        var ratio = Math.Min(1.0, lv / (double)Math.Max(1, def.MaxLevel));
        var c = def.CumulativeTo50;
        return ((long)(c.Hp * ratio), (long)(c.Attack * ratio), (long)(c.Defense * ratio));
    }
}
