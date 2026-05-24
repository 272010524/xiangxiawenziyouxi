using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Daily;
using Xiuxian.Game.Abstractions.LifeSkills;
using Xiuxian.Game.Abstractions.RunRing;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.LifeSkills;

public sealed class LifeSkillService(XiuxianDbContext db, GameConfigStore config, IDailyService daily, IRunRingService runRing) : ILifeSkillService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public async Task<string> FormatLifeSkillsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return "请先【注册】。";
        var maxE = GetMaxEnergy(p);
        return $"""
            =====生活技能=====
            ⛏挖矿 Lv.{p.MineLevel} 经验{p.MineExp}/{ExpNeed(p.MineLevel)}
            🌿采药 Lv.{p.HerbLevel} 经验{p.HerbExp}/{ExpNeed(p.HerbLevel)}
            🔨锻造 Lv.{p.ForgeLevel} 经验{p.ForgeExp}/{ExpNeed(p.ForgeLevel)}
            ⚗炼丹 Lv.{p.AlchemyLevel} 经验{p.AlchemyExp}/{ExpNeed(p.AlchemyLevel)}
            🍫精力：{p.Energy}/{maxE}
            =================
            【挖矿区域】【采药区域】【炼丹背包】【锻造背包】
            """;
    }

    public async Task<string> FormatMiningAreasAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return "请先【注册】。";
        var lines = config.Mining.Areas.Select(a =>
            $"{a.Id}.【{a.Name}】需Lv.{a.MinLevel} 采矿Lv.{a.MinMineLevel}{(p.CurrentMineAreaId == a.Id ? " 📍" : "")}");
        return $"""
            =====挖矿区域=====
            {string.Join("\n", lines)}
            ===============
            【移动挖矿#编号】【挖矿】挂机【挖矿#编号】单次采集
            【结束挖矿】结算
            """;
    }

    public async Task<string> FormatHerbAreasAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return "请先【注册】。";
        var lines = config.Herbs.Areas.Select(a =>
            $"{a.Id}.【{a.Name}】需Lv.{a.MinLevel} 采药Lv.{a.MinHerbLevel}{(p.CurrentHerbAreaId == a.Id ? " 📍" : "")}");
        return $"""
            =====采药区域=====
            {string.Join("\n", lines)}
            ===============
            【移动采药#编号】【采药】挂机【采药#编号】单次采集
            【结束采药】结算
            """;
    }

    public async Task<string> FormatAlchemyBagAsync(string wxId, int page, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return "请先【注册】。";
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var recipes = config.Alchemy.Recipes;
        var lines = recipes.Select(r =>
        {
            var cost = string.Join(" ", r.Cost.Select(c => $"{config.GetItemName(c.Key)}×{c.Value}[{InventoryHelper.Get(inv, c.Key)}/{c.Value}]"));
            return $"🧉{r.Id}.{r.Name}\n   {cost}";
        });
        return $"""
            =====丹药背包=====
            {string.Join("\n-----------------------\n", lines)}
            =================
            【炼丹#编号】炼制
            【丹药#编号】服用
            """;
    }

    public async Task<string> FormatForgeBagAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return "请先【注册】。";
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var lines = config.Forge.Recipes.Select(r =>
        {
            var cost = string.Join(" ", r.Cost.Select(c => $"{config.GetItemName(c.Key)}×{c.Value}"));
            return $"🔨{r.Id}.{r.Name} 成功率{(int)(r.SuccessRate * 100)}%\n   需:{cost}";
        });
        return $"""
            =====锻造背包=====
            {string.Join("\n", lines)}
            =================
            【锻造#编号】锻造（如锻造#1）
            """;
    }

    public async Task<(bool Ok, string Reply)> MoveMineAreaAsync(string wxId, int areaId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var area = config.Mining.Areas.FirstOrDefault(a => a.Id == areaId);
        if (area is null) return (false, "区域不存在");
        if (p.Level < area.MinLevel) return (false, $"需要角色 Lv.{area.MinLevel}");
        p.CurrentMineAreaId = areaId;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🆗已进入【{area.Name}】，可【挖矿】或【挖矿#1】");
    }

    public async Task<(bool Ok, string Reply)> MoveHerbAreaAsync(string wxId, int areaId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var area = config.Herbs.Areas.FirstOrDefault(a => a.Id == areaId);
        if (area is null) return (false, "区域不存在");
        if (p.Level < area.MinLevel) return (false, $"需要角色 Lv.{area.MinLevel}");
        p.CurrentHerbAreaId = areaId;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🆗已进入【{area.Name}】，可【采药】或【采药#1】");
    }

    public async Task<(bool Ok, string Reply)> StartMineAfkAsync(string wxId, CancellationToken cancellationToken)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (!string.IsNullOrEmpty(p.AfkType)) return (false, $"请先结束当前【{p.AfkType}】");
        var area = config.Mining.Areas.FirstOrDefault(a => a.Id == p.CurrentMineAreaId);
        if (area is null || p.Level < area.MinLevel || p.MineLevel < area.MinMineLevel)
            return (false, "等级不足或未进入矿区，【挖矿区域】→【移动挖矿#编号】");
        p.AfkType = "挖矿";
        p.AfkMapId = area.Id;
        p.AfkStartedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"⏱开始【挖矿】{area.Name}，上限{config.LifeSkills.MaxAfkHours}小时，【结束挖矿】结算");
    }

    public async Task<(bool Ok, string Reply)> StartHerbAfkAsync(string wxId, CancellationToken cancellationToken)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (!string.IsNullOrEmpty(p.AfkType)) return (false, $"请先结束当前【{p.AfkType}】");
        var area = config.Herbs.Areas.FirstOrDefault(a => a.Id == p.CurrentHerbAreaId);
        if (area is null || p.Level < area.MinLevel || p.HerbLevel < area.MinHerbLevel)
            return (false, "等级不足或未进入药区");
        p.AfkType = "采药";
        p.AfkMapId = area.Id;
        p.AfkStartedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"⏱开始【采药】{area.Name}，【结束采药】结算");
    }

    public Task<(bool Ok, string Reply)> EndMineAfkAsync(string wxId, CancellationToken cancellationToken) =>
        EndGatherAfkAsync(wxId, "挖矿", cancellationToken);

    public Task<(bool Ok, string Reply)> EndHerbAfkAsync(string wxId, CancellationToken cancellationToken) =>
        EndGatherAfkAsync(wxId, "采药", cancellationToken);

    public async Task<(bool Ok, string Reply)> MineOnceAsync(string wxId, int slot, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (!TrySpendEnergy(p, config.LifeSkills.EnergyCostMinePerAction))
            return (false, "精力不足");
        var area = config.Mining.Areas.FirstOrDefault(a => a.Id == p.CurrentMineAreaId);
        if (area is null) return (false, "请先【移动挖矿#编号】");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var drop = RollDrop(area, slot);
        if (drop is null) return (false, "无效采集位");
        InventoryHelper.Add(inv, drop.Value.ItemKey, drop.Value.Amount);
        p.MineExp += 2;
        TryLevelSkill(p, isMine: true);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"⛏采集获得 {config.GetItemName(drop.Value.ItemKey)}×{drop.Value.Amount}，采矿经验+2");
    }

    public async Task<(bool Ok, string Reply)> HerbOnceAsync(string wxId, int slot, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (!TrySpendEnergy(p, config.LifeSkills.EnergyCostHerbPerAction))
            return (false, "精力不足");
        var area = config.Herbs.Areas.FirstOrDefault(a => a.Id == p.CurrentHerbAreaId);
        if (area is null) return (false, "请先【移动采药#编号】");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var drop = RollDrop(area, slot);
        if (drop is null) return (false, "无效采集位");
        InventoryHelper.Add(inv, drop.Value.ItemKey, drop.Value.Amount);
        p.HerbExp += 2;
        TryLevelSkill(p, isMine: false);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🌿采集获得 {config.GetItemName(drop.Value.ItemKey)}×{drop.Value.Amount}，采药经验+2");
    }

    public async Task<(bool Ok, string Reply)> AlchemyAsync(string wxId, int recipeId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var recipe = config.Alchemy.Recipes.FirstOrDefault(r => r.Id == recipeId);
        if (recipe is null) return (false, "配方不存在，【炼丹背包】查看编号");
        if (p.AlchemyLevel < recipe.MinAlchemyLevel) return (false, $"炼丹等级需 Lv.{recipe.MinAlchemyLevel}");
        if (!TrySpendEnergy(p, config.LifeSkills.EnergyCostAlchemy)) return (false, "精力不足");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (!InventoryHelper.TryConsume(inv, recipe.Cost))
            return (false, "材料不足");
        InventoryHelper.Add(inv, recipe.Output, recipe.Count);
        p.AlchemyExp += config.LifeSkills.AlchemyExpPerCraft;
        TryLevelSkill(p, alchemy: true);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await daily.RecordTaskAsync(wxId, "alchemy", 1, cancellationToken);
        await runRing.RecordAlchemyAsync(wxId, cancellationToken);
        return (true, $"⚗炼成【{recipe.Name}】×{recipe.Count}");
    }

    public async Task<(bool Ok, string Reply)> ForgeAsync(string wxId, int recipeId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var recipe = config.Forge.Recipes.FirstOrDefault(r => r.Id == recipeId);
        if (recipe is null) return (false, "配方不存在");
        if (p.ForgeLevel < recipe.MinForgeLevel) return (false, $"锻造等级不足");
        if (!TrySpendEnergy(p, config.LifeSkills.EnergyCostForge)) return (false, "精力不足");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (!InventoryHelper.TryConsume(inv, recipe.Cost))
            return (false, "材料不足");
        InventoryHelper.Save(p, inv);
        if (Random.Shared.NextDouble() > recipe.SuccessRate)
        {
            InventoryHelper.Add(inv, "feitie", 1);
            InventoryHelper.Save(p, inv);
            await db.SaveChangesAsync(cancellationToken);
            await daily.RecordTaskAsync(wxId, "forge", 1, cancellationToken);
            await runRing.RecordForgeAsync(wxId, cancellationToken);
            return (true, "🔨锻造失败，获得废铁×1");
        }
        var equip = new { name = recipe.Name, attack = recipe.BonusAttack, defense = recipe.BonusDefense, realm = recipe.Realm };
        var json = JsonSerializer.Serialize(equip, JsonOpts);
        if (recipe.Slot == "weapon") p.EquippedWeaponJson = json;
        else p.EquippedArmorJson = json;
        p.ForgeExp += config.LifeSkills.ForgeExpPerCraft;
        TryLevelSkill(p, forge: true);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await daily.RecordTaskAsync(wxId, "forge", 1, cancellationToken);
        await runRing.RecordForgeAsync(wxId, cancellationToken);
        return (true, $"🆗锻造成功【{recipe.Name}】已装备");
    }

    public async Task<(bool Ok, string Reply)> UsePillAsync(string wxId, int recipeId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var recipe = config.Alchemy.Recipes.FirstOrDefault(r => r.Id == recipeId);
        if (recipe is null) return (false, "丹药编号无效");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (InventoryHelper.Get(inv, recipe.Output) < 1) return (false, "背包中没有该丹药");
        var daily = ParseDaily(p.PillDailyJson);
        var used = daily.GetValueOrDefault(recipe.Output);
        if (used >= recipe.DailyLimit) return (false, "今日服用已达上限");
        var item = config.GetItem(recipe.Output);
        inv[recipe.Output]--;
        if (inv[recipe.Output] <= 0) inv.Remove(recipe.Output);
        daily[recipe.Output] = used + 1;
        if (item?.Attack > 0) { /* permanent via potential simplified */ p.PotStrength += 0; }
        ApplyPillBonus(p, item);
        p.PillDailyJson = JsonSerializer.Serialize(daily, JsonOpts);
        InventoryHelper.Save(p, inv);
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"💊服用【{recipe.Name}】成功（今日{used + 1}/{recipe.DailyLimit}）");
    }

    private async Task<(bool Ok, string Reply)> EndGatherAfkAsync(string wxId, string type, CancellationToken cancellationToken)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.AfkType != type || p.AfkStartedAt is null) return (false, $"当前未在【{type}】");
        var elapsed = DateTimeOffset.UtcNow - p.AfkStartedAt.Value;
        var max = TimeSpan.FromHours(config.LifeSkills.MaxAfkHours);
        if (elapsed > max) elapsed = max;
        if (elapsed.TotalMinutes < 1)
        {
            ClearAfk(p);
            await db.SaveChangesAsync(cancellationToken);
            return (false, "不足1分钟无收益");
        }
        var hours = elapsed.TotalHours;
        var areaId = p.AfkMapId ?? 1;
        GatheringArea? area = type == "挖矿"
            ? config.Mining.Areas.FirstOrDefault(a => a.Id == areaId)
            : config.Herbs.Areas.FirstOrDefault(a => a.Id == areaId);
        if (area is null) return (false, "区域数据异常");

        var inv = InventoryHelper.Parse(p.InventoryJson);
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"⏹结束{type}，{elapsed.Hours}时{elapsed.Minutes:D2}分");
        foreach (var d in area.Drops.Where(x => x.PerHour))
        {
            var count = (int)(Random.Shared.Next(d.Min, d.Max + 1) * hours);
            if (count > 0)
            {
                InventoryHelper.Add(inv, d.Item, count);
                sb.AppendLine($"获得 {config.GetItemName(d.Item)}×{count}");
            }
        }
        if (type == "挖矿")
        {
            p.MineExp += (int)(config.LifeSkills.MineExpPerHour * hours);
            TryLevelSkill(p, isMine: true);
        }
        else
        {
            p.HerbExp += (int)(config.LifeSkills.HerbExpPerHour * hours);
            TryLevelSkill(p, isMine: false);
        }
        InventoryHelper.Save(p, inv);
        ClearAfk(p);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, sb.ToString());
    }

    private static void ApplyPillBonus(PlayerEntity p, ItemDef? item)
    {
        if (item is null) return;
        if (item.Hp > 0) p.PotConstitution += 1;
        if (item.Attack > 0) p.PotStrength += 1;
        if (item.Defense > 0) p.PotEndurance += 1;
        if (item.Hit > 0) p.PotAgility += 1;
    }

    private DropResult? RollDrop(GatheringArea area, int slot)
    {
        if (slot < 1 || slot > area.Drops.Count) return null;
        var d = area.Drops[slot - 1];
        var count = Random.Shared.Next(d.Min, d.Max + 1);
        return count > 0 ? new DropResult(d.Item, count) : null;
    }

    private readonly record struct DropResult(string ItemKey, int Amount);

    private void TryLevelSkill(PlayerEntity p, bool isMine = false, bool forge = false, bool alchemy = false)
    {
        if (isMine && p.MineExp >= ExpNeed(p.MineLevel)) { p.MineLevel++; p.MineExp = 0; }
        if (!isMine && !forge && !alchemy && p.HerbExp >= ExpNeed(p.HerbLevel)) { p.HerbLevel++; p.HerbExp = 0; }
        if (forge && p.ForgeExp >= ExpNeed(p.ForgeLevel)) { p.ForgeLevel++; p.ForgeExp = 0; }
        if (alchemy && p.AlchemyExp >= ExpNeed(p.AlchemyLevel)) { p.AlchemyLevel++; p.AlchemyExp = 0; }
    }

    private static int ExpNeed(int level) => 50 + level * 25;

    private int GetMaxEnergy(PlayerEntity p)
    {
        var cap = config.LifeSkills.EnergyCap;
        var baseE = config.LifeSkills.EnergyBase;
        if (p.Level > 180)
            return Math.Min(cap, baseE + (p.Level - 180) * config.LifeSkills.EnergyPerLevelAfter180);
        return baseE;
    }

    private bool TrySpendEnergy(PlayerEntity p, int cost)
    {
        var max = GetMaxEnergy(p);
        if (p.Energy < cost) return false;
        p.Energy -= cost;
        return true;
    }

    private static Dictionary<string, int> ParseDaily(string json) => InventoryHelper.Parse(json);

    private static void ClearAfk(PlayerEntity p)
    {
        p.AfkType = null;
        p.AfkMapId = null;
        p.AfkStartedAt = null;
    }

    private async Task<PlayerEntity?> RequirePlayer(string wxId, CancellationToken ct) =>
        await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
}
