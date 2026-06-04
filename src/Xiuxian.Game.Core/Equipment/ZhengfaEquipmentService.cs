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
            lines.Add(EquipmentDisplayFormatter.FormatEntryBlock(e, config: config) + affix + "\n---------------");
        }
        var refine = data.RefineEnabled ? "已开启🔓" : "已关闭🔒";
        var affixSt = data.AffixEnabled ? "已开启🔓" : "已关闭🔒";
        return $"""
            =====🧙我的装备🧙=====
            {string.Join("\n", lines)}
            装备洗练状态：{refine}
            装备附灵状态：{affixSt}
            【装备背包】【装备指令】
            【洗练#编号】【洗炼#编号】【附灵】【移灵】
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
            【熔炼#编号】熔炼获精炼经验
            【装备指令】更多指令
            """;
    }

    public Task<string> ShowEquipmentGuideAsync(CancellationToken ct = default) =>
        Task.FromResult("""
            =====🧙装备指令🧙=====
            【我的装备】六部位详情
            【装备背包】背包装备
            【装备#编号】穿戴
            【洗练#编号】洗练属性（须已穿戴）
            【附灵】【附灵武器#1】附灵
            【融合附灵#9】三同阶合一
            【装备精炼】精炼等级
            【熔炼#编号】分解装备
            【套装重铸#编号】随机换套装
            【指定套装重铸#编号#套装名】指定套装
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
        return EquipmentSlotRefineHelper.FormatRefinePanel(data, config);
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
        if (data.Equipped.TryGetValue(entry.Slot, out var prevId) && prevId != entry.Id)
        {
            var prev = data.Bag.FirstOrDefault(e => e.Id == prevId);
            if (prev is not null) EquipmentPotentialHelper.OnUnequip(p, prev);
        }
        EquipmentPotentialHelper.OnEquip(p, entry);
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
        var potGrant = EquipmentPotentialHelper.SumAllPotentialGrant(entry);
        if (potGrant > 0) lines.Add($"⭐全潜能+{potGrant}（可分配）");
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
        if (!config.IsEquipmentWashActive) return (false, "洗练规则未激活");
        var data = EquipmentStateHelper.Load(p);
        if (!data.RefineEnabled) return (false, "洗练已关闭，【开启洗练】");
        var entry = ResolveBagEntry(data, bagId);
        if (entry is null) return (false, "装备不存在");
        if (!data.Equipped.ContainsValue(entry.Id))
            return (false, "请先【装备#编号】穿上后再洗练");
        var stoneKey = config.EquipmentWashRules.WashStoneItemKey;
        var cost = EquipmentStatRollEngine.ResolveWashCost(entry, config);
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (InventoryHelper.Get(inv, stoneKey) < cost)
            return (false, $"需要{config.GetItemName(stoneKey)}×{cost}");
        InventoryHelper.TryConsume(inv, new Dictionary<string, int> { [stoneKey] = cost });
        entry.WashCount++;
        EquipmentStatRollEngine.RerollOnWash(entry, config);
        EquipmentStateHelper.Save(p, data);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        await runRing.RecordRefineAsync(wxId, ct);
        return (true, $"""
            🆗洗练成功,消耗了{cost}个{config.GetItemName(stoneKey)}
            {EquipmentDisplayFormatter.FormatEntryBlock(entry)}
            ✨该装备已洗练{entry.WashCount}次
            """);
    }

    public async Task<(bool Ok, string Reply)> AffixEquipAsync(
        string wxId, string slotKey, int tier, string? tierLabel = null, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (!ParseAffixSlot(slotKey, out var slot)) return (false, "部位错误，如【附灵武器#10】");
        var data = EquipmentStateHelper.Load(p);
        if (!data.AffixEnabled) return (false, "附灵已关闭");
        var entry = EquipmentStateHelper.GetEquipped(data, slot);
        if (entry is null) return (false, "该部位未装备");
        var scrollKey = !string.IsNullOrEmpty(tierLabel)
            ? EquipmentEnchantHelper.ScrollKeyForLabel(tierLabel)
            : EquipmentEnchantHelper.ScrollKeyForTier(tier);
        if (!TryConsumeScroll(data, p, scrollKey))
            return (false, $"需要{config.GetItemName(scrollKey)}×1");
        var (ok, err, enchant) = EquipmentEnchantHelper.TryEnchant(entry, tier, config, tierLabel);
        if (!ok) return (false, err ?? "附灵失败");
        EquipmentStateHelper.Save(p, data);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        var em = EquipmentStateHelper.SlotEmoji.GetValueOrDefault(slot, "📦");
        var lines = new List<string>
        {
            $"{em}{entry.Name}附灵成功",
            $"⭐附灵结果：{enchant!.TierDisplay}{enchant.QualityDisplay}"
        };
        if (enchant.FlatAttack > 0) lines.Add($"🗡攻击+{enchant.FlatAttack}");
        if (enchant.FlatDefense > 0) lines.Add($"🛡防御+{enchant.FlatDefense}");
        if (enchant.FlatHp > 0) lines.Add($"🩸生命+{enchant.FlatHp}");
        if (enchant.SpecialDisplay is not null) lines.Add($"✨{enchant.SpecialDisplay}");
        return (true, string.Join("\n", lines));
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
        if (!config.IsEquipmentRefineRulesActive) return (false, "精炼规则未激活");
        var data = EquipmentStateHelper.Load(p);
        var entry = ResolveBagEntry(data, bagId);
        if (entry is null) return (false, "装备不存在");
        if (entry.Locked) return (false, "锁定装备无法熔炼");
        if (data.Equipped.ContainsValue(entry.Id))
            return (false, "请先卸下装备");
        if (ImmortalBabyMath.IsEquipmentUsedByBaby(p, entry.Id))
            return (false, "该装备正在仙宝身上，请先【取下仙宝装备#位置】");
        var exp = EquipmentSlotRefineHelper.ResolveSmeltExp(entry, config);
        var slotCn = EquipmentStateHelper.SlotCn.GetValueOrDefault(entry.Slot, entry.Slot);
        data.Bag.Remove(entry);
        EquipmentSlotRefineHelper.AddExp(data, entry.Slot, exp, config);
        EquipmentStateHelper.Save(p, data);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"🆗成功熔炼了【{entry.Name}】,获得了{exp}{slotCn}精炼经验");
    }

    public async Task<(bool Ok, string Reply)> BulkSmeltAsync(string wxId, string? realmFilter, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var data = EquipmentStateHelper.Load(p);
        var equipped = data.Equipped.Values.ToHashSet();
        var lines = new List<string>();
        var toRemove = new List<EquipEntry>();
        foreach (var e in data.Bag)
        {
            if (equipped.Contains(e.Id) || e.Locked) continue;
            if (!string.IsNullOrEmpty(realmFilter) && e.RealmBand != realmFilter) continue;
            if (IsSmeltProtected(e)) continue;
            toRemove.Add(e);
        }
        var grouped = toRemove.GroupBy(e => e.Slot);
        foreach (var g in grouped)
        {
            var totalExp = g.Sum(e => EquipmentSlotRefineHelper.ResolveSmeltExp(e, config));
            EquipmentSlotRefineHelper.AddExp(data, g.Key, totalExp, config);
            lines.Add($"🆗成功熔炼了【{g.First().Name}】等{g.Count()}件,获得了{totalExp}点{EquipmentStateHelper.SlotCn.GetValueOrDefault(g.Key, g.Key)}精炼经验");
        }
        foreach (var e in toRemove) data.Bag.Remove(e);
        if (lines.Count == 0) return (false, "没有可熔炼的装备（已保留S+、未附灵与已穿戴）");
        EquipmentStateHelper.Save(p, data);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, string.Join("\n", lines));
    }

    public Task<string> ShowTransferMenuAsync(string wxId, CancellationToken ct = default)
    {
        var p = db.Players.AsNoTracking().FirstOrDefault(x => x.WxId == wxId);
        if (p is null) return Task.FromResult(ZhengfaTexts.NeedRegister);
        var data = EquipmentStateHelper.Load(p);
        var s = data.Transfer.SourceBagId is null ? "未选择" : $"#{data.Transfer.SourceBagId}";
        var t = data.Transfer.TargetBagId is null ? "未选择" : $"#{data.Transfer.TargetBagId}";
        return Task.FromResult($"""
            =====🧙移灵🧙=====
            移灵源（附灵装备）：{s}
            移灵目标（无附灵）：{t}
            【放入移灵#编号】【放入附灵#编号】
            【清空移灵】【开始移灵】
            """);
    }

    public async Task<(bool Ok, string Reply)> TransferPutSourceAsync(string wxId, int bagId, CancellationToken ct = default)
    {
        var (p, data, entry) = await RequireBagEntry(wxId, bagId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (entry!.Enchant is null) return (false, "该装备无附灵");
        data!.Transfer.SourceBagId = entry.Id;
        await SaveEquipment(p, data, ct);
        return (true, $"🆗成功添加移灵装备{entry.Name}");
    }

    public async Task<(bool Ok, string Reply)> TransferPutTargetAsync(string wxId, int bagId, CancellationToken ct = default)
    {
        var (p, data, entry) = await RequireBagEntry(wxId, bagId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (entry!.Enchant is not null) return (false, "该装备已附灵");
        data!.Transfer.TargetBagId = entry.Id;
        await SaveEquipment(p, data, ct);
        return (true, $"🆗成功添加附灵装备{entry.Name}");
    }

    public async Task<(bool Ok, string Reply)> TransferClearAsync(string wxId, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var data = EquipmentStateHelper.Load(p);
        data.Transfer = new EquipmentTransferSession();
        await SaveEquipment(p, data, ct);
        return (true, "🆗已清空移灵队列");
    }

    public async Task<(bool Ok, string Reply)> TransferExecuteAsync(string wxId, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (!config.IsEquipmentTransferActive) return (false, "移灵规则未激活");
        var data = EquipmentStateHelper.Load(p);
        var src = data.Bag.FirstOrDefault(e => e.Id == data.Transfer.SourceBagId);
        var dst = data.Bag.FirstOrDefault(e => e.Id == data.Transfer.TargetBagId);
        if (src is null || dst is null) return (false, "请先放入移灵源与目标装备");
        if (src.Enchant is null) return (false, "源装备无附灵");
        if (dst.Enchant is not null) return (false, "目标装备已附灵");
        if (!string.Equals(src.Slot, dst.Slot, StringComparison.OrdinalIgnoreCase))
            return (false, "附灵必须部位一致");
        var cost = (src.IsArtifact || dst.IsArtifact)
            ? config.EquipmentTransferRules.ArtifactScrollCost
            : config.EquipmentTransferRules.NormalScrollCost;
        var key = config.EquipmentTransferRules.ScrollItemKey;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (InventoryHelper.Get(inv, key) < cost)
            return (false, $"需要{config.GetItemName(key)}×{cost}");
        InventoryHelper.TryConsume(inv, new Dictionary<string, int> { [key] = cost });
        dst.Enchant = src.Enchant;
        dst.AffixLabel = src.AffixLabel;
        dst.AffixTier = src.AffixTier;
        src.Enchant = null;
        src.AffixLabel = "";
        data.Transfer = new EquipmentTransferSession();
        EquipmentStateHelper.Save(p, data);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"🆗成功转移附灵\n🆗消耗移灵符{cost}张");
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

    public async Task<(bool Ok, string Reply)> ReforgeSetRandomAsync(string wxId, int bagId, CancellationToken ct = default)
    {
        if (!config.IsEquipmentSetReforgeActive) return (false, "套装重铸未激活");
        var (p, data, entry) = await RequireBagEntry(wxId, bagId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (entry is null) return (false, "装备不存在");
        var rules = config.EquipmentSetReforgeRules;
        var (valid, err) = EquipmentSetReforgeHelper.ValidateTarget(entry, data!, rules);
        if (!valid) return (false, err!);
        var newSet = EquipmentSetReforgeHelper.PickRandomOtherSet(entry, config);
        if (newSet is null) return (false, "无其他套装可重铸");
        var hammerKey = rules.HammerItemKey;
        var cost = rules.RandomReforgeHammerCost;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (InventoryHelper.Get(inv, hammerKey) < cost)
            return (false, $"需要{config.GetItemName(hammerKey)}×{cost}");
        InventoryHelper.TryConsume(inv, new Dictionary<string, int> { [hammerKey] = cost });
        InventoryHelper.Save(p, inv);
        var oldName = entry.SetName;
        EquipmentSetReforgeHelper.ApplySet(entry, newSet);
        await SaveEquipment(p, data!, ct);
        return (true, $"""
            🆗套装重铸成功（消耗{config.GetItemName(hammerKey)}×{cost}）
            {oldName} → {newSet.DisplayName}
            {EquipmentDisplayFormatter.FormatEntryBlock(entry, config: config)}
            """);
    }

    public async Task<(bool Ok, string Reply)> ReforgeSetTargetedAsync(
        string wxId, int bagId, string setLabel, CancellationToken ct = default)
    {
        if (!config.IsEquipmentSetReforgeActive) return (false, "套装重铸未激活");
        var (p, data, entry) = await RequireBagEntry(wxId, bagId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (entry is null) return (false, "装备不存在");
        var rules = config.EquipmentSetReforgeRules;
        var (valid, err) = EquipmentSetReforgeHelper.ValidateTarget(entry, data!, rules);
        if (!valid) return (false, err!);
        var newSet = EquipmentSetReforgeHelper.ResolveSet(setLabel, config);
        if (newSet is null)
            return (false, "套装名无效（如暴君/游龙/破晓）");
        if (string.Equals(newSet.Key, entry.SetKey, StringComparison.OrdinalIgnoreCase))
            return (false, "已是该套装，无需重铸");
        var hammerKey = rules.HammerItemKey;
        var cost = rules.TargetedReforgeHammerCost;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (InventoryHelper.Get(inv, hammerKey) < cost)
            return (false, $"需要{config.GetItemName(hammerKey)}×{cost}");
        InventoryHelper.TryConsume(inv, new Dictionary<string, int> { [hammerKey] = cost });
        InventoryHelper.Save(p, inv);
        var oldName = entry.SetName;
        EquipmentSetReforgeHelper.ApplySet(entry, newSet);
        await SaveEquipment(p, data!, ct);
        return (true, $"""
            🆗指定套装重铸成功（消耗{config.GetItemName(hammerKey)}×{cost}）
            {oldName} → {newSet.DisplayName}
            {EquipmentDisplayFormatter.FormatEntryBlock(entry, config: config)}
            """);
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

    private static EquipEntry? ResolveBagEntry(ZhengfaEquipmentData data, int bagId) =>
        data.Bag.FirstOrDefault(e => e.Id == bagId) ?? data.Bag.ElementAtOrDefault(bagId - 1);

    private static bool IsSmeltProtected(EquipEntry e)
    {
        if (e.Enchant is null) return true;
        return e.Grade is "S" or "SS" or "SSS" or "EX" or "A";
    }

    private static bool TryConsumeScroll(ZhengfaEquipmentData data, Infrastructure.Data.Entities.PlayerEntity p, string key)
    {
        if (data.AffixScrolls.GetValueOrDefault(key) >= 1)
        {
            data.AffixScrolls[key]--;
            return true;
        }
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (InventoryHelper.Get(inv, key) < 1) return false;
        InventoryHelper.TryConsume(inv, new Dictionary<string, int> { [key] = 1 });
        InventoryHelper.Save(p, inv);
        return true;
    }

    private async Task SaveEquipment(
        Infrastructure.Data.Entities.PlayerEntity p, ZhengfaEquipmentData data, CancellationToken ct)
    {
        EquipmentStateHelper.Save(p, data);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    private async Task<(Infrastructure.Data.Entities.PlayerEntity? P, ZhengfaEquipmentData? Data, EquipEntry? Entry)>
        RequireBagEntry(string wxId, int bagId, CancellationToken ct)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return (null, null, null);
        var data = EquipmentStateHelper.Load(p);
        return (p, data, ResolveBagEntry(data, bagId));
    }

    private async Task<Infrastructure.Data.Entities.PlayerEntity?> RequirePlayer(string wxId, CancellationToken ct) =>
        await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
}
