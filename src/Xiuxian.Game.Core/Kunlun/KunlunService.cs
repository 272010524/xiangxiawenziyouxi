using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Kunlun;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Equipment;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Kunlun;

public sealed class KunlunService(
    XiuxianDbContext db,
    GameConfigStore config,
    Func<int, int, int>? reputationChestRoller = null) : IKunlunService
{
    private readonly Func<int, int, int> _chestRoll = reputationChestRoller
        ?? ((min, max) => Random.Shared.Next(min, max + 1));

    private KunlunReputationRewardsConfigFile Rep => config.KunlunReputationRewards;
    private KunlunDonationItemsConfigFile Donation => config.KunlunDonation;
    private KunlunExchangeShopConfigFile Shop => config.KunlunExchangeShop;

    public async Task<string> ShowKunlunAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return KunlunTexts.NeedRegister;
        if (p.Level < config.Kunlun.MinPlayerLevel)
            return $"需 Lv.{config.Kunlun.MinPlayerLevel} 方可进入昆仑山。";
        var server = await GetServerContributionAsync(cancellationToken);
        var shop = string.Join("\n", Shop.Entries.Select(e => $"{e.Id}.{e.Name} 🪶{e.Cost}"));
        return $"""
            =====🧙昆仑山🧙=====
            {KunlunInternal.FormatReputationLine(p.KunlunReputation, Rep)}
            🪶个人贡献：{p.KunlunFeathers}
            🌐全服贡献：{server}
            -----兑换-----
            {shop}
            =================
            【昆仑山捐献】【昆仑山兑换#编号】【领取昆仑山】
            【昆仑山药材】【昆仑山矿石】【昆仑山丹药】【昆仑山装备】
            【使用昆仑山声望宝箱#数量】
            """;
    }

    public Task<string> ShowDonateMenuAsync(string wxId, CancellationToken cancellationToken = default) =>
        Task.FromResult("""
            =====昆仑山捐献=====
            【昆仑山装备】【昆仑山药材】【昆仑山矿石】【昆仑山丹药】
            【捐献装备#背包装备编号】【一键捐献装备】
            【捐献药材#编号#数量】【一键捐献药材】【一键捐献药材#编号】
            """);

    public async Task<string> ShowDonateCategoryAsync(string wxId, string categoryKey, int page, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return KunlunTexts.NeedRegister;
        if (p.Level < config.Kunlun.MinPlayerLevel)
            return $"需 Lv.{config.Kunlun.MinPlayerLevel}";
        var cat = GetCategory(categoryKey);
        if (cat is null) return KunlunTexts.CmdError;
        if (cat.Pages.Count == 0)
            return $"=====🧙{cat.DisplayName}🧙=====\n（暂无条目）";
        page = Math.Clamp(page, 1, cat.Pages.Max(p => p.Page));
        var pg = cat.Pages.FirstOrDefault(x => x.Page == page) ?? cat.Pages[0];
        var lines = pg.Entries.Select(e =>
            $"{e.ListIndex}.{e.Label} +{e.FeathersPerUnit}🪶/个 日限{e.DailyLimit}");
        return $"""
            =====🧙{pg.Title}（{page}/{cat.Pages.Count}）🧙=====
            {string.Join("\n", lines)}
            【{cat.DisplayName}#{Math.Min(page + 1, cat.Pages.Count)}】下一页
            """;
    }

    public async Task<(bool Ok, string Reply)> DonateEquipmentAsync(string wxId, int bagIndex, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, KunlunTexts.NeedRegister);
        var levelErr = LevelError(p);
        if (levelErr is not null) return (false, levelErr);
        var data = EquipmentStateHelper.Load(p);
        var entry = data.Bag.FirstOrDefault(e => e.Id == bagIndex);
        if (entry is null) return (false, KunlunTexts.CmdError);
        if (!KunlunInternal.CanDonateEquipment(entry, data, sOnly: false))
            return (false, KunlunTexts.NothingToDonate);
        var feathers = KunlunInternal.FeathersForEquipment(entry, Donation);
        data.Bag.Remove(entry);
        foreach (var kv in data.Equipped.Where(x => x.Value == bagIndex).ToList())
            data.Equipped.Remove(kv.Key);
        EquipmentStateHelper.Save(p, data);
        await AddContributionAsync(p, feathers, cancellationToken);
        return (true, $"🪶捐献【{entry.Name}】+{feathers}贡献\n当前🪶{p.KunlunFeathers}");
    }

    public async Task<(bool Ok, string Reply)> BatchDonateEquipmentAsync(
        string wxId, string? realmTag, bool sOnly, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, KunlunTexts.NeedRegister);
        var levelErr = LevelError(p);
        if (levelErr is not null) return (false, levelErr);
        var data = EquipmentStateHelper.Load(p);
        var candidates = data.Bag
            .Where(e => KunlunInternal.CanDonateEquipment(e, data, sOnly))
            .Where(e => string.IsNullOrEmpty(realmTag) || MatchesRealmFilter(e, realmTag))
            .OrderBy(e => e.Id)
            .ToList();
        if (candidates.Count == 0) return (false, KunlunTexts.NothingToDonate);
        var lines = new List<string>();
        var total = 0;
        foreach (var e in candidates)
        {
            var f = KunlunInternal.FeathersForEquipment(e, Donation);
            total += f;
            lines.Add($"{e.Name}+{f}");
            data.Bag.Remove(e);
            foreach (var kv in data.Equipped.Where(x => x.Value == e.Id).ToList())
                data.Equipped.Remove(kv.Key);
        }
        EquipmentStateHelper.Save(p, data);
        await AddContributionAsync(p, total, cancellationToken);
        return (true, $"🪶一键捐献{lines.Count}件 共+{total}🪶\n{string.Join(" ", lines)}\n当前🪶{p.KunlunFeathers}");
    }

    public async Task<(bool Ok, string Reply)> DonateMaterialAsync(
        string wxId, string categoryKey, int listIndex, int count, CancellationToken cancellationToken = default)
    {
        if (count < 1) return (false, KunlunTexts.CmdError);
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, KunlunTexts.NeedRegister);
        var levelErr = LevelError(p);
        if (levelErr is not null) return (false, levelErr);
        var cat = GetMaterialCategory(categoryKey);
        if (cat is null) return (false, KunlunTexts.CmdError);
        var entry = KunlunInternal.FindEntry(cat, listIndex);
        if (entry is null || string.IsNullOrEmpty(entry.ItemKey))
            return (false, KunlunTexts.CmdError);
        var daily = KunlunInternal.EnsureDailyReset(p);
        var dKey = KunlunInternal.DailyEntryKey(cat.Key, listIndex);
        var used = daily.Counts.GetValueOrDefault(dKey);
        var remain = Math.Max(0, entry.DailyLimit - used);
        if (remain == 0) return (false, KunlunTexts.NothingToDonate);
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var have = InventoryHelper.Get(inv, entry.ItemKey);
        var donate = Math.Min(Math.Min(count, have), remain);
        if (donate <= 0) return (false, KunlunTexts.NothingToDonate);
        if (!InventoryHelper.TryRemove(inv, entry.ItemKey!, donate))
            return (false, KunlunTexts.NothingToDonate);
        InventoryHelper.Save(p, inv);
        daily.Counts[dKey] = used + donate;
        KunlunInternal.SaveDaily(p, daily);
        var feathers = donate * entry.FeathersPerUnit;
        await AddContributionAsync(p, feathers, cancellationToken);
        return (true, $"🪶{config.GetItemName(entry.ItemKey)}×{donate} +{feathers}贡献\n当前🪶{p.KunlunFeathers}");
    }

    public async Task<(bool Ok, string Reply)> BatchDonateMaterialOneAsync(
        string wxId, string categoryKey, int listIndex, CancellationToken cancellationToken = default) =>
        await DonateMaterialAsync(wxId, categoryKey, listIndex, int.MaxValue, cancellationToken);

    public async Task<(bool Ok, string Reply)> BatchDonateMaterialAllAsync(
        string wxId, string categoryKey, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, KunlunTexts.NeedRegister);
        var levelErr = LevelError(p);
        if (levelErr is not null) return (false, levelErr);
        var cat = GetMaterialCategory(categoryKey);
        if (cat is null) return (false, KunlunTexts.CmdError);
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var daily = KunlunInternal.EnsureDailyReset(p);
        var lines = new List<string>();
        var totalFeathers = 0;
        foreach (var entry in KunlunInternal.AllEntries(cat).Where(e => !string.IsNullOrEmpty(e.ItemKey)).OrderBy(e => e.ListIndex))
        {
            var dKey = KunlunInternal.DailyEntryKey(cat.Key, entry.ListIndex);
            var used = daily.Counts.GetValueOrDefault(dKey);
            var remain = Math.Max(0, entry.DailyLimit - used);
            var have = InventoryHelper.Get(inv, entry.ItemKey!);
            var donate = Math.Min(have, remain);
            if (donate <= 0) continue;
            if (!InventoryHelper.TryRemove(inv, entry.ItemKey!, donate))
                continue;
            daily.Counts[dKey] = used + donate;
            var f = donate * entry.FeathersPerUnit;
            totalFeathers += f;
            lines.Add($"{config.GetItemName(entry.ItemKey!)}×{donate}+{f}");
        }
        if (totalFeathers == 0) return (false, KunlunTexts.NothingToDonate);
        InventoryHelper.Save(p, inv);
        KunlunInternal.SaveDaily(p, daily);
        await AddContributionAsync(p, totalFeathers, cancellationToken);
        return (true, $"🪶一键捐献\n{string.Join("\n", lines)}\n共+{totalFeathers}🪶 当前{p.KunlunFeathers}");
    }

    public async Task<(bool Ok, string Reply)> ExchangeAsync(string wxId, int itemId, int count, CancellationToken cancellationToken = default)
    {
        if (count < 1) return (false, KunlunTexts.CmdError);
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, KunlunTexts.NeedRegister);
        var levelErr = LevelError(p);
        if (levelErr is not null) return (false, levelErr);
        var item = Shop.Entries.FirstOrDefault(x => x.Id == itemId);
        if (item is null) return (false, KunlunTexts.CmdError);
        var cost = item.Cost * count;
        if (p.KunlunFeathers < cost) return (false, $"贡献不足，需要🪶{cost}");
        p.KunlunFeathers -= cost;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        InventoryHelper.Add(inv, item.GrantKey, item.GrantCount * count);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🎁【{item.Name}】×{item.GrantCount * count}\n-🪶{cost} 剩余🪶{p.KunlunFeathers}");
    }

    public async Task<(bool Ok, string Reply)> ClaimWeeklyAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, KunlunTexts.NeedRegister);
        var levelErr = LevelError(p);
        if (levelErr is not null) return (false, levelErr);
        var week = KunlunInternal.IsoWeekKey();
        if (string.Equals(p.KunlunWeeklyClaimIsoWeek, week, StringComparison.Ordinal))
            return (false, KunlunTexts.WeeklyAlready);
        var tier = KunlunInternal.ResolveTier(Rep, p.KunlunReputation);
        if (tier?.WeeklyRewards is null)
            return (false, "当前声望档无可领取周奖励");
        p.KunlunWeeklyClaimIsoWeek = week;
        var rewards = tier.WeeklyRewards;
        p.KunlunFeathers += rewards.KunlunContribution;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        foreach (var kv in rewards.Items)
            InventoryHelper.Add(inv, kv.Key, kv.Value);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        var itemLines = rewards.Items.Select(kv => $"{config.GetItemName(kv.Key)}×{kv.Value}");
        return (true, $"🎁【{tier.Name}】周奖\n🪶+{rewards.KunlunContribution}\n{string.Join(" ", itemLines)}");
    }

    public Task<(bool Ok, string Reply)> UseReputationChestAsync(string wxId, int count, CancellationToken cancellationToken = default) =>
        UseChestCoreAsync(wxId, count, null, cancellationToken);

    public Task<(bool Ok, string Reply)> UseReputationChestByBagAsync(
        string wxId, int bagIndex, int count, CancellationToken cancellationToken = default) =>
        UseChestCoreAsync(wxId, count, bagIndex, cancellationToken);

    public async Task<(bool Ok, string Reply)> CultivateAsync(string wxId, int hours, CancellationToken cancellationToken = default)
    {
        if (hours < 1 || hours > 12) return (false, KunlunTexts.CmdError);
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, KunlunTexts.NeedRegister);
        var levelErr = LevelError(p);
        if (levelErr is not null) return (false, levelErr);
        if (!string.IsNullOrEmpty(p.AfkType))
            return (false, $"请先结束【{p.AfkType}】");
        var totalCost = config.Kunlun.CultivateEntryCost + config.Kunlun.CultivateCrystalPerHour * hours;
        if (p.SpiritCrystals < totalCost)
            return (false, $"需要灵晶×{totalCost}");
        p.SpiritCrystals -= totalCost;
        var cult = config.Kunlun.CultivateCultivationPerHour * hours * Math.Max(1, p.Level / 30);
        p.Cultivation += cult;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🧘昆仑山修炼{hours}小时，修为+{cult}");
    }

    public async Task<(bool Ok, string Reply)> DonateCrystalsAsync(string wxId, int units, CancellationToken cancellationToken = default)
    {
        if (units < 1) return (false, KunlunTexts.CmdError);
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, KunlunTexts.NeedRegister);
        var levelErr = LevelError(p);
        if (levelErr is not null) return (false, levelErr);
        var crystals = units * config.Kunlun.DonateCrystalsPer100;
        if (p.SpiritCrystals < crystals) return (false, $"灵晶不足{crystals}");
        p.SpiritCrystals -= crystals;
        var add = units * config.Kunlun.FeathersPer100Crystals;
        await AddContributionAsync(p, add, cancellationToken);
        return (true, $"🪶灵晶捐献 +{add}贡献 当前🪶{p.KunlunFeathers}");
    }

    private async Task<(bool Ok, string Reply)> UseChestCoreAsync(
        string wxId, int count, int? bagIndex, CancellationToken cancellationToken)
    {
        if (count < 1) return (false, KunlunTexts.CmdError);
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, KunlunTexts.NeedRegister);
        var key = Rep.ReputationChestItemKey;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var have = InventoryHelper.Get(inv, key);
        if (have < count) return (false, KunlunTexts.NothingToDonate);
        if (!InventoryHelper.TryRemove(inv, key, count))
            return (false, KunlunTexts.NothingToDonate);
        InventoryHelper.Save(p, inv);
        var totalRep = 0;
        for (var i = 0; i < count; i++)
            totalRep += _chestRoll(Rep.ReputationChestMin, Rep.ReputationChestMax);
        var before = p.KunlunReputation;
        p.KunlunReputation = Math.Min(Rep.ReputationCap, p.KunlunReputation + totalRep);
        var gained = p.KunlunReputation - before;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"""
            📦使用声望宝箱×{count}
            声望+{gained}（随机累计{totalRep}，封顶后实际+{gained}）
            {KunlunInternal.FormatReputationLine(p.KunlunReputation, Rep)}
            """);
    }

    private async Task AddContributionAsync(PlayerEntity p, int feathers, CancellationToken cancellationToken)
    {
        p.KunlunFeathers += feathers;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        var server = await db.KunlunServerStates.FirstOrDefaultAsync(x => x.Id == 1, cancellationToken);
        if (server is null)
        {
            server = new KunlunServerStateEntity { Id = 1, TotalContribution = feathers };
            db.KunlunServerStates.Add(server);
        }
        else
            server.TotalContribution += feathers;
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<long> GetServerContributionAsync(CancellationToken cancellationToken)
    {
        var s = await db.KunlunServerStates.AsNoTracking().FirstOrDefaultAsync(x => x.Id == 1, cancellationToken);
        return s?.TotalContribution ?? 0;
    }

    private async Task<PlayerEntity?> RequirePlayerAsync(string wxId, CancellationToken cancellationToken) =>
        await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);

    private string? LevelError(PlayerEntity p) =>
        p.Level < config.Kunlun.MinPlayerLevel ? $"需 Lv.{config.Kunlun.MinPlayerLevel}" : null;

    private KunlunDonationCategoryConfig? GetMaterialCategory(string categoryKey)
    {
        var key = categoryKey.ToLowerInvariant() switch
        {
            "药材" or "herb" => "herb",
            "矿石" or "ore" => "ore",
            "丹药" or "pill" => "pill",
            _ => categoryKey
        };
        return Donation.Categories.FirstOrDefault(c =>
            c.Key.Equals(key, StringComparison.OrdinalIgnoreCase) &&
            c.Key is "herb" or "ore" or "pill");
    }

    private KunlunDonationCategoryConfig? GetCategory(string categoryKey)
    {
        var key = categoryKey switch
        {
            "装备" => "equipment",
            "药材" => "herb",
            "矿石" => "ore",
            "丹药" => "pill",
            _ => categoryKey
        };
        return Donation.Categories.FirstOrDefault(c =>
            c.Key.Equals(key, StringComparison.OrdinalIgnoreCase) ||
            c.DisplayName.Equals(categoryKey, StringComparison.OrdinalIgnoreCase));
    }

    private static bool MatchesRealmFilter(EquipEntry e, string realmTag) =>
        e.Name.Contains(realmTag, StringComparison.OrdinalIgnoreCase) ||
        (e.Grade?.Contains(realmTag, StringComparison.OrdinalIgnoreCase) ?? false);
}
