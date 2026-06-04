using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Equipment;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Gm;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Equipment;

public sealed class NormalEquipmentForgeService(XiuxianDbContext db, GameConfigStore config) : INormalEquipmentForgeService
{
    public Task<string> FormatForgeMenuAsync(string wxId, CancellationToken cancellationToken = default)
    {
        if (!config.IsNormalEquipmentActive)
            return Task.FromResult("❌普通装备锻造配置未激活。");
        var keys = string.Join(" / ", config.EquipmentRealms.RealmBands
            .Where(b => b.MinLevel <= 360)
            .Select(b => b.Key)
            .Take(8));
        return Task.FromResult($"""
            =====🔨普通锻造🔨=====
            【锻造#境界key#部位】如【锻造#1#武器】
            境界 key 为 equipment_realms 各段 minLevel（示例：{keys}…）
            部位：武器/帽子/衣服/手镯/腰带/鞋子
            ==================
            """);
    }

    public async Task<(bool Ok, string Reply)> ForgeAsync(
        string wxId, string realmKey, string slotLabel, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (!config.IsNormalEquipmentActive) return (false, "❌普通装备锻造未激活");
        if (!NormalEquipmentGenerator.TryParseSlot(slotLabel, out var slot))
            return (false, "❌部位无效");
        var rule = ResolveForgeRule(realmKey, slot);
        if (rule is null) return (false, "❌该境界/部位暂无锻造规则");

        if (p.Energy < rule.EnergyCost) return (false, "❌精力不足");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        foreach (var (key, need) in rule.CostItems)
        {
            if (InventoryHelper.Get(inv, key) < need)
                return (false, $"❌缺少{config.GetItemName(key)}×{need}");
        }

        var rate = EquipmentForgeSuccessCalculator.CalcNormalForgeSuccessRate(p, config, rule.SuccessRate);
        var okRoll = Random.Shared.NextDouble() < rate;
        if (!okRoll && rule.FailPolicy != "keep_materials")
        {
            foreach (var (key, need) in rule.CostItems)
                InventoryHelper.TryConsume(inv, new Dictionary<string, int> { [key] = need / 2 });
        }
        else if (okRoll)
        {
            foreach (var (key, need) in rule.CostItems)
                InventoryHelper.TryConsume(inv, new Dictionary<string, int> { [key] = need });
        }
        else
        {
            foreach (var (key, need) in rule.CostItems)
                InventoryHelper.TryConsume(inv, new Dictionary<string, int> { [key] = need });
        }

        p.Energy -= rule.EnergyCost;
        InventoryHelper.Save(p, inv);
        if (!okRoll)
        {
            p.ForgeExp += Math.Max(1, rule.ForgeExpGain / 2);
            await Save(p, cancellationToken);
            return (false, $"@{Display(p)}\n❌锻造失败（成功率{rate * 100:F1}%），锻造经验+{rule.ForgeExpGain / 2}");
        }

        var data = EquipmentStateHelper.Load(p);
        var entry = NormalEquipmentGenerator.Generate(config, realmKey, slot);
        entry.Id = data.NextBagId++;
        data.Bag.Add(entry);
        EquipmentStateHelper.Save(p, data);
        p.ForgeExp += rule.ForgeExpGain;
        await Save(p, cancellationToken);
        return (true, $"""
            @{Display(p)}
            🆗锻造成功【{entry.Name}】
            ⭐评级:{entry.Grade}
            {EquipmentDisplayFormatter.FormatEntryBlock(entry, showCaps: true, config: config)}
            🔝锻造经验:{rule.ForgeExpGain}
            🍫扣除精力:{rule.EnergyCost}
            🆔装备编号:{entry.Id}
            """);
    }

    public async Task<(bool Ok, string Reply)> GmGrantEquipmentAsync(
        string gmWxId, string targetKey, string realmKey, string grade, string slotLabel,
        CancellationToken cancellationToken = default)
    {
        var gm = await db.Players.FirstOrDefaultAsync(x => x.WxId == gmWxId, cancellationToken);
        if (gm is null || !PlayerFlagsHelper.IsGm(gm)) return (false, "❌无 GM 权限");
        var target = await ResolveTarget(targetKey, cancellationToken) ?? gm;
        if (!NormalEquipmentGenerator.TryParseSlot(slotLabel, out var slot))
            return (false, "❌部位无效");
        if (string.Equals(grade, "EX", StringComparison.OrdinalIgnoreCase))
            return (false, "❌普通装备不出 EX 评级");

        var data = EquipmentStateHelper.Load(target);
        var entry = NormalEquipmentGenerator.Generate(config, realmKey, slot, grade.ToUpperInvariant());
        entry.Id = data.NextBagId++;
        data.Bag.Add(entry);
        EquipmentStateHelper.Save(target, data);
        await Save(target, cancellationToken);
        return (true, $"✅已向 {Display(target)} 发放【{entry.Name}】{entry.Grade} 背包#{data.Bag.Count}");
    }

    public async Task<(bool Ok, string Reply)> GmDeleteEquipmentAsync(
        string gmWxId, string targetKey, int bagIndex, CancellationToken cancellationToken = default)
    {
        var gm = await db.Players.FirstOrDefaultAsync(x => x.WxId == gmWxId, cancellationToken);
        if (gm is null || !PlayerFlagsHelper.IsGm(gm)) return (false, "❌无 GM 权限");
        var target = await ResolveTarget(targetKey, cancellationToken) ?? gm;
        var data = EquipmentStateHelper.Load(target);
        var entry = data.Bag.ElementAtOrDefault(bagIndex - 1);
        if (entry is null) return (false, "❌背包装备不存在");
        if (data.Equipped.ContainsValue(entry.Id))
            return (false, "❌请先【取下#编号】再删除");
        data.Bag.Remove(entry);
        EquipmentStateHelper.Save(target, data);
        await Save(target, cancellationToken);
        return (true, $"✅已删除 {Display(target)} 背包装备【{entry.Name}】");
    }

    public async Task<(bool Ok, string Reply)> GmClearEquipmentBagAsync(
        string gmWxId, string targetKey, CancellationToken cancellationToken = default)
    {
        var gm = await db.Players.FirstOrDefaultAsync(x => x.WxId == gmWxId, cancellationToken);
        if (gm is null || !PlayerFlagsHelper.IsGm(gm)) return (false, "❌无 GM 权限");
        var target = await ResolveTarget(targetKey, cancellationToken) ?? gm;
        var data = EquipmentStateHelper.Load(target);
        var equippedIds = data.Equipped.Values.ToHashSet();
        var removed = data.Bag.RemoveAll(e => !equippedIds.Contains(e.Id));
        EquipmentStateHelper.Save(target, data);
        await Save(target, cancellationToken);
        return (true, $"✅已清空 {Display(target)} 背包装备 {removed} 件（已穿戴保留）");
    }

    public async Task<(bool Ok, string Reply)> UnequipAsync(
        string wxId, int bagIndex, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var data = EquipmentStateHelper.Load(p);
        var entry = data.Bag.ElementAtOrDefault(bagIndex - 1) ?? data.Bag.FirstOrDefault(e => e.Id == bagIndex);
        if (entry is null) return (false, "❌装备不存在");
        if (!data.Equipped.TryGetValue(entry.Slot, out var eqId) || eqId != entry.Id)
            return (false, "❌该装备未穿戴");
        EquipmentPotentialHelper.OnUnequip(p, entry);
        data.Equipped.Remove(entry.Slot);
        EquipmentStateHelper.Save(p, data);
        await Save(p, cancellationToken);
        return (true, $"🆗已取下【{entry.Name}】，属性已回退");
    }

    private async Task<PlayerEntity?> RequirePlayer(string wxId, CancellationToken ct) =>
        await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);

    private async Task<PlayerEntity?> ResolveTarget(string key, CancellationToken ct)
    {
        key = key.Trim();
        return await db.Players.FirstOrDefaultAsync(x => x.WxId == key || x.NickName == key, ct);
    }

    private async Task Save(PlayerEntity p, CancellationToken ct)
    {
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    private static string Display(PlayerEntity p) => string.IsNullOrWhiteSpace(p.NickName) ? p.WxId : p.NickName!;

    private EquipmentForgeRuleDef? ResolveForgeRule(string realmKey, string slot)
    {
        var direct = config.EquipmentForge.ForgeRules.FirstOrDefault(r =>
            r.RealmBand == realmKey && string.Equals(r.Slot, slot, StringComparison.OrdinalIgnoreCase));
        if (direct is not null) return direct;

        var band = config.EquipmentRealms.RealmBands.FirstOrDefault(b => b.Key == realmKey);
        if (band is null && int.TryParse(realmKey, out var lv))
            band = config.EquipmentRealms.RealmBands.FirstOrDefault(b => lv >= b.MinLevel && lv <= b.MaxLevel);
        if (band is null) return null;

        var template = config.EquipmentForge.ForgeRules
            .Where(r => string.Equals(r.Slot, slot, StringComparison.OrdinalIgnoreCase))
            .OrderBy(r => int.TryParse(r.RealmBand, out var k) ? k : 9999)
            .FirstOrDefault();
        if (template is null) return null;

        var baseBand = config.EquipmentRealms.RealmBands.FirstOrDefault(b => b.Key == template.RealmBand)
                       ?? config.EquipmentRealms.RealmBands.OrderBy(b => b.MinLevel).First();
        var ratio = band.StatScale / Math.Max(0.25, baseBand.StatScale);

        return new EquipmentForgeRuleDef
        {
            RealmBand = band.Key,
            Slot = slot,
            CostItems = template.CostItems.ToDictionary(
                kv => kv.Key,
                kv => Math.Max(1, (int)Math.Round(kv.Value * ratio))),
            EnergyCost = Math.Max(5, (int)Math.Round(template.EnergyCost * Math.Sqrt(ratio))),
            SuccessRate = template.SuccessRate,
            ForgeExpGain = Math.Max(1, (int)Math.Round(template.ForgeExpGain * ratio)),
            FailPolicy = template.FailPolicy,
        };
    }
}
