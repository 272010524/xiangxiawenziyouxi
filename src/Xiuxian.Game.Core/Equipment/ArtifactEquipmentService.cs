using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Equipment;
using Xiuxian.Game.Abstractions.Messages;
using Xiuxian.Game.Abstractions.WeChat;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Bot;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Equipment;

public sealed class ArtifactEquipmentService(
    XiuxianDbContext db,
    GameConfigStore config,
    BotSettingsStore botSettings,
    IWeChatSender sender) : IArtifactEquipmentService
{
    private static readonly string[] GradeOrder = ["E", "D", "C", "B", "A", "S", "SS", "SSS", "EX"];

    public Task<string> ShowMenuAsync(CancellationToken ct = default) =>
        Task.FromResult("""
            =====🧙仙器🧙=====
            【锻造器胚】3件同境界S+普通装→器胚
            【放入锻造#1#背包编号】选材料
            【开始锻造】完成器胚
            【锻造仙器#境界#部位】如【锻造仙器#91#武器】
            【锻造套装仙器#境界#部位】额外消耗仙器本源
            【成长值转移】【放入仙器#1#编号】【放入仙器#2#编号】【开始转移】
            【融合仙器#身上编号#材料编号】吞噬仙器升成长
            ==================
            """);

    public async Task<string> ShowBlankForgeAsync(string wxId, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var data = EquipmentStateHelper.Load(p);
        var rules = config.ArtifactForgeRules;
        var lines = data.BlankForge.MaterialBagIds.Select((id, i) => $"{i + 1}.背包#{id}");
        return $"""
            =====🧙锻造器胚🧙=====
            需{rules.BlankMaterialCount}件同境界【{rules.MinMaterialGrade}】及以上普通装备（任意部位）
            已放入：{(lines.Any() ? string.Join(" ", lines) : "无")}
            【放入锻造#1#编号】【清空锻造】【开始锻造】
            """;
    }

    public async Task<(bool Ok, string Reply)> PutBlankMaterialAsync(string wxId, int slot, int bagId, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var data = EquipmentStateHelper.Load(p);
        var entry = ResolveBagEntry(data, bagId);
        if (entry is null) return (false, "装备不存在");
        if (entry.IsArtifact) return (false, "仙器不能作为器胚材料");
        if (!GradeAtLeast(entry.Grade, config.ArtifactForgeRules.MinMaterialGrade))
            return (false, $"需要{config.ArtifactForgeRules.MinMaterialGrade}及以上装备");
        if (data.Equipped.ContainsValue(entry.Id))
            return (false, "请先卸下装备");
        while (data.BlankForge.MaterialBagIds.Count < slot)
            data.BlankForge.MaterialBagIds.Add(0);
        if (slot < 1 || slot > config.ArtifactForgeRules.BlankMaterialCount)
            return (false, $"位置1-{config.ArtifactForgeRules.BlankMaterialCount}");
        if (slot <= data.BlankForge.MaterialBagIds.Count)
            data.BlankForge.MaterialBagIds[slot - 1] = entry.Id;
        else
            data.BlankForge.MaterialBagIds.Add(entry.Id);
        await Save(p, data, ct);
        return (true, $"🆗已放入【{entry.Name}】到位置{slot}");
    }

    public async Task<(bool Ok, string Reply)> ClearBlankForgeAsync(string wxId, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var data = EquipmentStateHelper.Load(p);
        data.BlankForge = new ArtifactBlankForgeSession();
        await Save(p, data, ct);
        return (true, "🆗已清空锻造材料");
    }

    public async Task<(bool Ok, string Reply)> FinishBlankForgeAsync(string wxId, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (!config.IsArtifactForgeActive) return (false, "仙器锻造未激活");
        var rules = config.ArtifactForgeRules;
        var data = EquipmentStateHelper.Load(p);
        if (data.BlankForge.MaterialBagIds.Count < rules.BlankMaterialCount)
            return (false, $"需要放入{rules.BlankMaterialCount}件装备");
        var mats = data.BlankForge.MaterialBagIds.Take(rules.BlankMaterialCount)
            .Select(id => data.Bag.FirstOrDefault(e => e.Id == id)).Where(e => e is not null).Cast<EquipEntry>().ToList();
        if (mats.Count < rules.BlankMaterialCount) return (false, "材料无效");
        if (rules.RequireSameRealmBand && mats.Select(m => m.RealmBand).Distinct().Count() > 1)
            return (false, "材料须同境界段");
        foreach (var m in mats)
        {
            if (m.Locked) return (false, $"【{m.Name}】已锁定");
            data.Bag.Remove(m);
        }
        data.BlankForge = new ArtifactBlankForgeSession();
        var inv = InventoryHelper.Parse(p.InventoryJson);
        InventoryHelper.Add(inv, rules.BlankItemKey, 1);
        InventoryHelper.Save(p, inv);
        await Save(p, data, ct);
        return (true, $"🆗器胚锻造成功！获得{config.GetItemName(rules.BlankItemKey)}×1");
    }

    public async Task<(bool Ok, string Reply)> ForgeArtifactAsync(
        string wxId, string realmKey, string slotLabel, CancellationToken ct = default) =>
        await ForgeCoreAsync(wxId, realmKey, slotLabel, setKey: null, ct);

    public async Task<(bool Ok, string Reply)> ForgeSetArtifactAsync(
        string wxId, string realmKey, string slotLabel, string? setKey, CancellationToken ct = default) =>
        await ForgeCoreAsync(wxId, realmKey, slotLabel, setKey ?? PickSetKey(), ct);

    public async Task<string> ShowGrowthTransferAsync(string wxId, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var data = EquipmentStateHelper.Load(p);
        var cost = config.ArtifactGrowthRules.TransferCrystalCost;
        return $"""
            =====🧙成长值转移🧙=====
            仙器#1：{(data.GrowthTransfer.FirstBagId is null ? "未选" : $"#{data.GrowthTransfer.FirstBagId}")}
            仙器#2：{(data.GrowthTransfer.SecondBagId is null ? "未选" : $"#{data.GrowthTransfer.SecondBagId}")}
            消耗灵晶×{cost}，交换两件仙器成长等级
            【放入仙器#1#编号】【放入仙器#2#编号】【开始成长转移】
            """;
    }

    public async Task<(bool Ok, string Reply)> PutGrowthTransferAsync(string wxId, int slot, int bagId, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var data = EquipmentStateHelper.Load(p);
        var entry = ResolveBagEntry(data, bagId);
        if (entry is null) return (false, "装备不存在");
        if (!entry.IsArtifact) return (false, "请选择仙器");
        if (slot == 1) data.GrowthTransfer.FirstBagId = entry.Id;
        else if (slot == 2) data.GrowthTransfer.SecondBagId = entry.Id;
        else return (false, "槽位只能是1或2");
        await Save(p, data, ct);
        return (true, $"🆗已选仙器【{entry.Name}】");
    }

    public async Task<(bool Ok, string Reply)> ExecuteGrowthTransferAsync(string wxId, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (!config.IsArtifactGrowthActive) return (false, "成长规则未激活");
        var data = EquipmentStateHelper.Load(p);
        var a = data.Bag.FirstOrDefault(e => e.Id == data.GrowthTransfer.FirstBagId);
        var b = data.Bag.FirstOrDefault(e => e.Id == data.GrowthTransfer.SecondBagId);
        if (a is null || b is null) return (false, "请先放入两件仙器");
        if (!a.IsArtifact || !b.IsArtifact) return (false, "仅仙器可转移成长");
        var cost = config.ArtifactGrowthRules.TransferCrystalCost;
        if (p.SpiritCrystals < cost) return (false, $"需要灵晶×{cost}");
        p.SpiritCrystals -= cost;
        (a.GrowthLevel, b.GrowthLevel) = (b.GrowthLevel, a.GrowthLevel);
        (a.GrowthFedProgress, b.GrowthFedProgress) = (b.GrowthFedProgress, a.GrowthFedProgress);
        ArtifactGenerator.RecalcGrowthValue(a, config);
        ArtifactGenerator.RecalcGrowthValue(b, config);
        data.GrowthTransfer = new ArtifactGrowthTransferSession();
        await Save(p, data, ct);
        return (true, $"🆗成长值已交换\n【{a.Name}】成长Lv{a.GrowthLevel}\n【{b.Name}】成长Lv{b.GrowthLevel}");
    }

    public async Task<(bool Ok, string Reply)> FuseGrowthAsync(
        string wxId, int equippedBagId, int feedBagId, CancellationToken ct = default)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var data = EquipmentStateHelper.Load(p);
        var host = ResolveBagEntry(data, equippedBagId);
        var feed = ResolveBagEntry(data, feedBagId);
        if (host is null || feed is null) return (false, "装备不存在");
        if (!host.IsArtifact || !feed.IsArtifact) return (false, "需均为仙器");
        if (!data.Equipped.ContainsValue(host.Id)) return (false, "第一件须为已穿戴仙器（用背包编号）");
        if (host.Id == feed.Id) return (false, "不能吞噬自身");
        if (host.GrowthLevel >= config.ArtifactGrowthRules.MaxGrowthLevel)
            return (false, "成长已满级");
        var need = ArtifactGrowthHelper.FeedRequiredForNextLevel(host.GrowthLevel, config);
        host.GrowthFedProgress += 1 + feed.GrowthLevel;
        data.Bag.Remove(feed);
        while (host.GrowthFedProgress >= need && host.GrowthLevel < config.ArtifactGrowthRules.MaxGrowthLevel)
        {
            host.GrowthFedProgress -= need;
            host.GrowthLevel++;
            need = ArtifactGrowthHelper.FeedRequiredForNextLevel(host.GrowthLevel, config);
        }
        ArtifactGenerator.RecalcGrowthValue(host, config);
        await Save(p, data, ct);
        return (true, $"""
            🆗融合成功，吞噬【{feed.Name}】
            【{host.Name}】{ArtifactGrowthHelper.FormatGrowthLine(host, config)}
            """);
    }

    private async Task<(bool Ok, string Reply)> ForgeCoreAsync(
        string wxId, string realmKey, string slotLabel, string? setKey, CancellationToken ct)
    {
        var p = await RequirePlayer(wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (!config.IsArtifactForgeActive) return (false, "仙器锻造未激活");
        if (!NormalEquipmentGenerator.TryParseSlot(slotLabel, out var slot))
            return (false, "部位无效");
        var rule = config.ArtifactForgeRules.ArtifactForgeRules
                       .FirstOrDefault(r => r.RealmBand == realmKey)
                   ?? config.ArtifactForgeRules.ArtifactForgeRules.FirstOrDefault();
        if (rule is null) return (false, "该境界暂未开放仙器锻造");
        var setRule = setKey is not null
            ? config.ArtifactForgeRules.SetForgeRules.FirstOrDefault(r => r.RealmBand == realmKey)
            : null;
        var energy = setRule?.EnergyCost ?? rule.EnergyCost;
        if (p.Energy < energy) return (false, $"精力不足，需要{energy}");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var blankKey = config.ArtifactForgeRules.BlankItemKey;
        var qilingKey = config.ArtifactForgeRules.QilingItemKey;
        if (InventoryHelper.Get(inv, blankKey) < rule.BlankCost)
            return (false, $"需要{config.GetItemName(blankKey)}×{rule.BlankCost}");
        if (InventoryHelper.Get(inv, qilingKey) < rule.QilingCost)
            return (false, $"需要{config.GetItemName(qilingKey)}×{rule.QilingCost}");
        if (setRule is not null)
        {
            var benKey = config.ArtifactForgeRules.BenyuanItemKey;
            if (InventoryHelper.Get(inv, benKey) < setRule.BenyuanCost)
                return (false, $"套装锻造需要{config.GetItemName(benKey)}×{setRule.BenyuanCost}");
            InventoryHelper.TryConsume(inv, new Dictionary<string, int> { [benKey] = setRule.BenyuanCost });
        }

        var rate = Math.Min(
            config.ArtifactForgeRules.MaxSuccessPercent,
            config.ArtifactForgeRules.BaseSuccessPercent + p.ForgeLevel * config.ArtifactForgeRules.ForgeLevelBonusPercent);
        var ok = Random.Shared.NextDouble() * 100 < rate;
        if (!ok)
        {
            InventoryHelper.TryConsume(inv, new Dictionary<string, int> { [blankKey] = rule.BlankCost });
            InventoryHelper.Save(p, inv);
            p.Energy -= energy / 2;
            p.ForgeExp += 20;
            await db.SaveChangesAsync(ct);
            return (false, $"❌仙器锻造失败（成功率{rate:F1}%），仅损失器胚");
        }

        InventoryHelper.TryConsume(inv, new Dictionary<string, int>
        {
            [blankKey] = rule.BlankCost,
            [qilingKey] = rule.QilingCost
        });
        InventoryHelper.Save(p, inv);
        p.Energy -= energy;
        p.ForgeExp += 50;

        var data = EquipmentStateHelper.Load(p);
        var entry = ArtifactGenerator.Generate(config, realmKey, slot, setKey);
        entry.Id = data.NextBagId++;
        data.Bag.Add(entry);
        EquipmentStateHelper.Save(p, data);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        var nick = p.NickName ?? "道友";
        var reply = $"""
            🆗锻造成功【{entry.Name}】
            ⭐评级:{entry.Grade}
            {EquipmentDisplayFormatter.FormatEntryBlock(entry, showCaps: true, config: config)}
            🔝锻造经验:50
            🍫扣除精力:{energy}
            🆔装备编号:{entry.Id}
            """;
        if (entry.Grade is "EX" or "SSS")
        {
            var announce = $"📢【全服公告】{nick} 锻造出 {entry.Grade} 仙器【{entry.Name}】！";
            await BroadcastAsync(announce, ct);
            reply += $"\n{announce}";
        }
        return (true, reply);
    }

    private async Task BroadcastAsync(string text, CancellationToken ct)
    {
        foreach (var room in botSettings.GetBoundChatRooms())
        {
            try
            {
                await sender.SendAsync(new OutboundMessage { ChatId = room.Id, Text = text }, ct);
            }
            catch { /* ignore */ }
        }
    }

    private static string PickSetKey() =>
        new[] { "youlong", "meiying", "baojun", "emo", "buxiu", "niepan", "poxiao", "caijue" }[
            Random.Shared.Next(8)];

    private static bool GradeAtLeast(string grade, string min)
    {
        var gi = Array.IndexOf(GradeOrder, grade.ToUpperInvariant());
        var mi = Array.IndexOf(GradeOrder, min.ToUpperInvariant());
        return gi >= 0 && mi >= 0 && gi >= mi;
    }

    private static EquipEntry? ResolveBagEntry(ZhengfaEquipmentData data, int bagId) =>
        data.Bag.FirstOrDefault(e => e.Id == bagId) ?? data.Bag.ElementAtOrDefault(bagId - 1);

    private async Task Save(PlayerEntity p, ZhengfaEquipmentData data, CancellationToken ct)
    {
        EquipmentStateHelper.Save(p, data);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    private async Task<PlayerEntity?> RequirePlayer(string wxId, CancellationToken ct) =>
        await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
}
