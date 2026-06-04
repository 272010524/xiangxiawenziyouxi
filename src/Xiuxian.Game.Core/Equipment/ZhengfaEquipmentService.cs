using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Equipment;
using Xiuxian.Game.Abstractions.NascentSoul;
using Xiuxian.Game.Abstractions.RunRing;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Babies;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Equipment;

public sealed class ZhengfaEquipmentService(
    XiuxianDbContext db,
    GameConfigStore config,
    INascentSoulService nascent,
    IRunRingService runRing) : IZhengfaEquipmentService
{
    public async Task<string> ShowMyEquipmentAsync(string wxId, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var data = EquipmentStateHelper.Load(p);
        if (data.Bag.Count == 0) { EquipmentStateHelper.SeedStarter(data); EquipmentStateHelper.Save(p, data); }
        var lines = new List<string>();
        foreach (var (slot, emoji) in EquipmentStateHelper.SlotEmoji)
        {
            var e = EquipmentStateHelper.GetEquipped(data, slot);
            if (e is null)
            {
                lines.Add($"{emoji}{EquipmentStateHelper.SlotCn[slot]}:未装备");
                lines.Add("---------------");
                continue;
            }
            var setTag = EquipmentStateHelper.FormatSetTag(e);
            var affix = string.IsNullOrEmpty(e.AffixLabel) ? "" : $"\n🌀{e.AffixLabel}";
            lines.Add($"""
                {emoji}{EquipmentStateHelper.SlotCn[slot]}:{setTag}{e.Name}🔒
                🌟评分:{e.Grade} 💧洗练:{e.WashCount}
                🗡攻击:{e.Attack} 🛡防御:{e.Defense} 🩸生命:{e.Hp}
                ⚒精炼+{e.RefineBonus}{affix}
                ---------------
                """);
        }
        var refine = data.RefineEnabled ? "已开启🔓" : "已关闭🔒";
        var affixSt = data.AffixEnabled ? "已开启🔓" : "已关闭🔒";
        return $"""
            =====🧙我的装备🧙=====
            {string.Join("\n", lines)}
            装备洗练状态：{refine}
            装备附灵状态：{affixSt}
            【装备背包】【装备指令】
            【洗练#编号】【附灵】
            """;
    }

    public async Task<string> ShowEquipmentBagAsync(string wxId, int page = 1, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var data = EquipmentStateHelper.Load(p);
        const int per = 8;
        var total = Math.Max(1, (int)Math.Ceiling(data.Bag.Count / (double)per));
        page = Math.Clamp(page, 1, total);
        var slice = data.Bag.Skip((page - 1) * per).Take(per);
        var lines = slice.Select(e =>
        {
            var em = EquipmentStateHelper.SlotEmoji.GetValueOrDefault(e.Slot, "📦");
            var setTag = EquipmentStateHelper.FormatSetTag(e);
            var aff = string.IsNullOrEmpty(e.AffixLabel) ? "" : $"\n🌀{e.AffixLabel}";
            return $"""
                {data.Bag.IndexOf(e) + 1}.{em}{setTag}{e.Name}🔒
                🌟评分:{e.Grade}
                🗡{e.Attack} 🛡{e.Defense}{aff}
                --------------------------
                """;
        });
        return $"""
            =====🧙装备背包🧙=====
            {string.Join("\n", lines)}
            🎒当前拥有:{data.Bag.Count}/80
            ===============
            【装备背包#{(page >= total ? 1 : page + 1)}】翻页（{page}/{total}）
            【装备#编号】穿上装备
            【熔炼#编号】熔炼装备获灵石
            【装备指令】更多指令
            """;
    }

    public Task<string> ShowEquipmentGuideAsync(CancellationToken ct = default) =>
        Task.FromResult("""
            =====🧙装备指令🧙=====
            【我的装备】六部位详情
            【装备背包】背包装备
            【装备#编号】穿戴
            【洗练#编号】洗练属性
            【附灵】【附灵武器#1】附灵
            【融合附灵#9】三同阶合一
            【装备精炼】精炼等级
            【熔炼#编号】分解装备
            【开启洗练】【关闭洗练】
            【秘境#地图编号】秘境探索
            【购买矿石#编号#数量】
            """);

    public async Task<string> ShowAffixMenuAsync(string wxId, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var data = EquipmentStateHelper.Load(p);
        int Get(string k) => data.AffixScrolls.GetValueOrDefault(k);
        var body = string.Join("\n", EquipmentStateHelper.SlotEmoji.Keys.Select(slot =>
        {
            var e = EquipmentStateHelper.GetEquipped(data, slot);
            var label = e?.AffixLabel ?? "未附灵";
            var bonus = e?.AffixTier > 0 ? $"+{e.AffixTier * 120}" : "";
            return $"{EquipmentStateHelper.SlotCn[slot]}附灵：{label} {bonus}";
        }));
        return $"""
            =====🧙附灵🧙=====
            📜一阶附灵符:{Get("yijie_fuling")}个
            📜九阶附灵符:{Get("jiujie_fuling")}个
            📜十阶附灵符:{Get("shijie_fuling")}个
            -------------------------------
            {body}
            -------------------------------
            🌀附灵阵：{data.AffixScrolls.Values.Sum()}阶
            【附灵武器#1】【附灵衣服#1】等
            【融合附灵#9】三同阶合成下一阶
            【一键融合附灵】背包全部融合
            """;
    }

    public async Task<string> ShowRefinePanelAsync(string wxId, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var data = EquipmentStateHelper.Load(p);
        return $"""
            ====🧙装备精炼🧙====
            ⚔武器    精炼等级：{data.WeaponRefineLevel}
            🎩帽子    精炼等级：{Math.Max(0, data.WeaponRefineLevel - 2)}
            🥋衣服    精炼等级：{Math.Max(0, data.WeaponRefineLevel - 3)}
            ====================
            【洗练#编号】消耗洗练石强化
            """;
    }

    public Task<string> ShowOreShopAsync(CancellationToken ct = default)
    {
        var lines = config.OreShop.Items.Select(i => $"{i.Id}.{i.Name} 🧼{i.Price}");
        return Task.FromResult($"""
            ====🧙矿石商城🧙====
            {string.Join("\n", lines)}
            =================
            【购买矿石#编号】购买矿石
            【购买矿石#编号#数量】批量购买
            """);
    }

    public async Task<(bool Ok, string Reply)> EquipFromBagAsync(string wxId, int bagId, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var data = EquipmentStateHelper.Load(p);
        var entry = data.Bag.FirstOrDefault(e => e.Id == bagId) ?? data.Bag.ElementAtOrDefault(bagId - 1);
        if (entry is null) return (false, "装备不存在");
        var snapBefore = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        data.Equipped[entry.Slot] = entry.Id;
        EquipmentStateHelper.Save(p, data);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        var snapAfter = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        var setBonus = ArtifactSetBonusCalculator.Resolve(p, config);
        var lines = new List<string>
        {
            $"🆗成功装备【{entry.Name}】{EquipmentStateHelper.FormatSetTag(entry)}"
        };
        if (entry.Attack > 0) lines.Add($"🗡攻击+{entry.Attack}");
        if (entry.Defense > 0) lines.Add($"🛡防御+{entry.Defense}");
        if (entry.Hp > 0) lines.Add($"🩸生命+{entry.Hp}");
        var powerDelta = snapAfter.CombatPower - snapBefore.CombatPower;
        lines.Add($"💪战力变化{(powerDelta >= 0 ? "+" : "")}{powerDelta}");
        if (setBonus?.ActivationLine is not null)
            lines.Add(setBonus.ActivationLine);
        else if (setBonus?.SummaryLine is not null)
            lines.Add($"套装【{setBonus.SetDisplayName}】{setBonus.PieceCount}件：{setBonus.SummaryLine}");
        return (true, string.Join("\n", lines));
    }

    public async Task<(bool Ok, string Reply)> RefineByIndexAsync(string wxId, int bagId, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var data = EquipmentStateHelper.Load(p);
        if (!data.RefineEnabled) return (false, "洗练已关闭，【开启洗练】");
        var entry = data.Bag.FirstOrDefault(e => e.Id == bagId) ?? data.Bag.ElementAtOrDefault(bagId - 1);
        if (entry is null) return (false, "装备不存在");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (InventoryHelper.Get(inv, "xilian_shi") < 2)
            return (false, "需要洗练石×2");
        inv["xilian_shi"] = InventoryHelper.Get(inv, "xilian_shi") - 2;
        if (inv["xilian_shi"] <= 0) inv.Remove("xilian_shi");
        entry.WashCount++;
        entry.Attack += Random.Shared.Next(1, 8);
        entry.Defense += Random.Shared.Next(0, 5);
        entry.Grade = entry.WashCount > 5 ? "A" : entry.WashCount > 2 ? "B" : "C";
        if (entry.Slot == "weapon") data.WeaponRefineLevel++;
        EquipmentStateHelper.Save(p, data);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        await runRing.RecordRefineAsync(wxId, ct);
        return (true, $"""
            🆗洗练成功,消耗了2个洗练石
            {entry.Name}
            ⭐评级:{entry.Grade}
            🗡攻击:{entry.Attack} 🛡防御:{entry.Defense}
            """);
    }

    public async Task<(bool Ok, string Reply)> AffixEquipAsync(string wxId, string slotKey, int tier, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (!ParseAffixSlot(slotKey, out var slot)) return (false, "部位错误，如【附灵武器#1】");
        var data = EquipmentStateHelper.Load(p);
        if (!data.AffixEnabled) return (false, "附灵已关闭");
        var entry = EquipmentStateHelper.GetEquipped(data, slot);
        if (entry is null) return (false, "该部位未装备");
        var key = tier switch { 1 => "yijie_fuling", 9 => "jiujie_fuling", 10 => "shijie_fuling", _ => "yijie_fuling" };
        if (data.AffixScrolls.GetValueOrDefault(key) < 1)
            return (false, $"需要{TierName(tier)}附灵符×1");
        data.AffixScrolls[key] = data.AffixScrolls.GetValueOrDefault(key) - 1;
        entry.AffixTier = tier;
        entry.AffixLabel = $"{tier}阶附灵【上】";
        if (entry.Slot == "weapon") entry.Attack += tier * 80;
        else entry.Defense += tier * 60;
        EquipmentStateHelper.Save(p, data);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"🆗{EquipmentStateHelper.SlotCn[slot]}附灵成功 {entry.AffixLabel}");
    }

    public async Task<(bool Ok, string Reply)> MergeAffixAsync(string wxId, int tier, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var data = EquipmentStateHelper.Load(p);
        var key = tier switch { 1 => "yijie_fuling", 9 => "jiujie_fuling", _ => "yijie_fuling" };
        if (data.AffixScrolls.GetValueOrDefault(key) < 3)
            return (false, $"需要{TierName(tier)}附灵符×3才能融合");
        data.AffixScrolls[key] -= 3;
        var nextKey = tier >= 9 ? "shijie_fuling" : "jiujie_fuling";
        data.AffixScrolls[nextKey] = data.AffixScrolls.GetValueOrDefault(nextKey) + 1;
        EquipmentStateHelper.Save(p, data);
        await db.SaveChangesAsync(ct);
        return (true, $"🆗融合成功\n📜{TierName(tier + 1)}附灵符数量+1");
    }

    public async Task<(bool Ok, string Reply)> SmeltAsync(string wxId, int bagId, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var data = EquipmentStateHelper.Load(p);
        var entry = data.Bag.FirstOrDefault(e => e.Id == bagId) ?? data.Bag.ElementAtOrDefault(bagId - 1);
        if (entry is null) return (false, "装备不存在");
        if (entry.Locked) return (false, "锁定装备无法熔炼");
        if (data.Equipped.ContainsValue(entry.Id))
            return (false, "请先卸下装备");
        if (ImmortalBabyMath.IsEquipmentUsedByBaby(p, entry.Id))
            return (false, "该装备正在仙宝身上，请先【取下仙宝装备#位置】");
        data.Bag.Remove(entry);
        var stones = entry.Attack + entry.Defense + entry.Hp * 2 + 500;
        p.SpiritStones += stones;
        EquipmentStateHelper.Save(p, data);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"🆗熔炼【{entry.Name}】获得灵石{stones}");
    }

    public async Task<(bool Ok, string Reply)> ToggleRefineAsync(string wxId, bool enable, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var data = EquipmentStateHelper.Load(p);
        data.RefineEnabled = enable;
        EquipmentStateHelper.Save(p, data);
        await db.SaveChangesAsync(ct);
        return (true, enable ? "🔓成功开启装备洗练" : "🔒成功关闭装备洗练");
    }

    public async Task<(bool Ok, string Reply)> ToggleAffixAsync(string wxId, bool enable, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var data = EquipmentStateHelper.Load(p);
        data.AffixEnabled = enable;
        EquipmentStateHelper.Save(p, data);
        await db.SaveChangesAsync(ct);
        return (true, enable ? "🔓成功开启装备附灵" : "🔒成功关闭装备附灵");
    }

    public async Task<(bool Ok, string Reply)> BuyOreAsync(string wxId, int oreId, int count, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (count < 1) count = 1;
        var item = config.OreShop.Items.FirstOrDefault(i => i.Id == oreId);
        if (item is null) return (false, "矿石编号不存在");
        var cost = item.Price * count;
        if (p.SpiritStones < cost) return (false, $"灵石不足，需要{cost}");
        p.SpiritStones -= cost;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        InventoryHelper.Add(inv, item.ItemKey, count);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"🆗购买{item.Name}×{count}，消耗灵石{cost}");
    }

    public async Task<(bool Ok, string Reply)> ExploreSecretRealmAsync(string wxId, int mapId, CancellationToken ct = default)
    {
        if (mapId <= 0)
        {
            var p0 = await RequirePlayer(wxId, ct);
            if (p0 is null) return (false, ZhengfaTexts.NeedRegister);
            mapId = p0.CurrentMapId;
        }
        var (ok, reply) = await nascent.ExploreAsync(wxId, mapId, ct);
        if (!ok) return (false, reply);
        await runRing.RecordExploreAsync(wxId, ct);
        var p = await RequirePlayer(wxId, ct);
        if (p is not null)
        {
            var flags = PlayerFlagsHelper.Load(p);
            flags.MapExplorePercent[mapId.ToString()] = Math.Min(100,
                flags.MapExplorePercent.GetValueOrDefault(mapId.ToString()) + Random.Shared.Next(8, 18));
            PlayerFlagsHelper.Save(p, flags);
            await db.SaveChangesAsync(ct);
        }
        var mapName = config.Maps.Maps.FirstOrDefault(m => m.Id == mapId)?.Name ?? $"地图{mapId}";
        var wrapped = reply.Replace("元婴在", "你神识潜入秘境").Replace("探索", "摸索");
        return (true, $"{ZhengfaNarratives.SecretRealm(mapName)}\n{wrapped}");
    }

    private static bool ParseAffixSlot(string slotKey, out string slot)
    {
        slot = slotKey.ToLowerInvariant() switch
        {
            "武器" or "weapon" => "weapon",
            "帽子" or "hat" => "hat",
            "衣服" or "clothes" => "clothes",
            "手镯" or "bracelet" => "bracelet",
            "腰带" or "belt" => "belt",
            "鞋子" or "shoes" => "shoes",
            _ => ""
        };
        return slot.Length > 0;
    }

    private static string TierName(int t) => t switch { 10 => "十", 9 => "九", _ => "一" };

    private async Task<Infrastructure.Data.Entities.PlayerEntity?> RequirePlayer(string wxId, CancellationToken ct) =>
        await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
}
