using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Daily;
using Xiuxian.Game.Abstractions.LifeSkills;
using Xiuxian.Game.Abstractions.RunRing;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.LifeSkills;

public sealed class LifeSkillService(XiuxianDbContext db, GameConfigStore config, IDailyService daily, IRunRingService runRing) : ILifeSkillService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public async Task<string> FormatLifeSkillsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var maxE = GetMaxEnergy(p);
        var mineBonus = p.MineLevel * 42;
        var herbBonus = p.HerbLevel * 53;
        var forgeBonus = p.ForgeLevel * 6;
        var fishBonus = p.FishingCountToday > 0 ? p.FishingCountToday : 0;
        return $"""
            ====⛏挖矿等级：{p.MineLevel} ⛏====
            攻击+{p.MineLevel * 4}  经验值:{p.MineExp}/{ExpNeed(p.MineLevel)}
            水晶加成：{mineBonus}%
            每小时矿石采集数5-7个
            ====🌿采药等级：{p.HerbLevel}🌿====
            防御+{p.HerbLevel * 5}  经验值:{p.HerbExp}/{ExpNeed(p.HerbLevel)}
            仙草加成：{herbBonus}%
            每小时药材采集数6-8个
            ====🔨锻造等级：{p.ForgeLevel}🔨====
            生命+{forgeBonus * 6}  经验值:{p.ForgeExp}/{ExpNeed(p.ForgeLevel)}
            锻造成功率加成：{p.ForgeLevel * 0.2:F1}%
            ====⚗炼丹等级：{p.AlchemyLevel}⚗====
            经验值:{p.AlchemyExp}/{ExpNeed(p.AlchemyLevel)}
            炼丹成功率加成：{p.AlchemyLevel * 0.2:F1}%
            ====🎣钓鱼等级：{fishBonus}🎣====
            经验值:0/{ExpNeed(1)}
            ===============
            🍫精力:{p.Energy}/{maxE}
            ===============
            【挖矿区域】查看可挖矿区域
            【采药区域】查看可采药区域
            【锻造背包】查看详细背包
            【丹药背包】查看合成公式
            """;
    }

    public async Task<string> FormatMyPillsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var lines = new List<string>();
        var idx = 1;
        foreach (var r in config.Alchemy.Recipes.OrderBy(x => x.Id))
        {
            var count = InventoryHelper.Get(inv, r.Output);
            if (count <= 0) continue;
            lines.Add($"{idx}.{r.Name}×{count}");
            idx++;
        }
        if (lines.Count == 0)
            return "=====🧙我的丹药🧙=====\n暂无丹药\n=================\n【丹药背包】查看配方";
        return $"""
            =====🧙我的丹药🧙=====
            {string.Join("\n", lines)}
            =================
            【丹药背包】查看丹药详情
            【炼丹#编号】进行炼丹
            【丹药#编号】使用丹药
            【丹药#编号#数量】批量使用
            """;
    }

    public async Task<string> FormatMiningAreasAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var area = config.Mining.Areas.FirstOrDefault(a => a.Id == p.CurrentMineAreaId);
        if (area is not null)
        {
            var inv = InventoryHelper.Parse(p.InventoryJson);
            var dropLines = area.Drops.Select((d, i) =>
                $"{i + 1}.{config.GetItemName(d.Item)}:{InventoryHelper.Get(inv, d.Item)}个");
            return $"""
                ====⛏{area.Name}⛏====
                水晶收益：20/小时

                {string.Join("\n", dropLines)}
                =================
                【挖矿#编号】开始挖矿
                【附近玩家】查看当前地图玩家
                """;
        }
        var lines = config.Mining.Areas.Select(a =>
            $"{a.Id}.【{a.Name}】需Lv.{a.MinLevel} 采矿Lv.{a.MinMineLevel}");
        return $"""
            =====挖矿区域=====
            {string.Join("\n", lines)}
            ===============
            【移动挖矿#编号】
            """;
    }

    public async Task<string> FormatHerbAreasAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var area = config.Herbs.Areas.FirstOrDefault(a => a.Id == p.CurrentHerbAreaId);
        if (area is not null)
        {
            var inv = InventoryHelper.Parse(p.InventoryJson);
            var dropLines = area.Drops.Select((d, i) =>
                $"{i + 1}.{config.GetItemName(d.Item)}:{InventoryHelper.Get(inv, d.Item)}个");
            return $"""
                ====⛏{area.Name}⛏====
                仙草收益:20/小时

                {string.Join("\n", dropLines)}
                =================
                【采药#编号】挖掘对应编号药材
                【附近玩家】查看当前地图玩家
                """;
        }
        var lines = config.Herbs.Areas.Select(a =>
            $"{a.Id}.【{a.Name}】需Lv.{a.MinLevel} 采药Lv.{a.MinHerbLevel}");
        return $"""
            =====采药区域=====
            {string.Join("\n", lines)}
            ===============
            【移动采药#编号】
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

    public async Task<string> FormatForgeBagAsync(string wxId, int page = 1, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var tiers = config.ForgeTiers.Tiers;
        var perPage = Math.Max(1, config.ForgeTiers.PerPage);
        var totalPages = Math.Max(1, (int)Math.Ceiling(tiers.Count / (double)perPage));
        page = Math.Clamp(page, 1, totalPages);
        var slice = tiers.Skip((page - 1) * perPage).Take(perPage);
        var blocks = slice.Select(t =>
        {
            var baseHave = InventoryHelper.Get(inv, t.BaseOre);
            var baseName = config.GetItemName(t.BaseOre);
            if (string.IsNullOrEmpty(baseName) || baseName == t.BaseOre)
                baseName = t.BaseOre == "xuantie" ? "玄铁" : "水晶";
            var oreLines = string.Join("\n", t.Ores.Select(o =>
                $"🪨{o.Name}[{InventoryHelper.Get(inv, o.Key)}/{o.Cost}] 装备({o.EquipLevels})"));
            return $"""
                🧙‍♂{t.Label}
                💠{baseName}[{baseHave}/{t.BaseOreCost}]
                {oreLines}
                -----------------------
                """;
        });
        return $"""
            =====🧙锻造背包🧙=====
            {string.Join("\n", blocks)}
            =================
            【锻造背包#{page + 1}】翻页（{page}/{totalPages}）
            【锻造#境界#装备类型】如【锻造#元婴#剑】
            """;
    }

    public async Task<(bool Ok, string Reply)> ForgeByRealmSlotAsync(
        string wxId, string realmKey, string slotType, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var realm = config.Realms.Realms.FirstOrDefault(r =>
            r.Name.Contains(realmKey, StringComparison.OrdinalIgnoreCase) ||
            realmKey.Contains(r.Name, StringComparison.OrdinalIgnoreCase));
        if (realm is null)
            return (false, "❌指令错误,正确示例为【锻造#元婴#剑】");
        if (!config.ForgeTiers.SlotTypes.TryGetValue(slotType, out var slot))
            return (false, "❌装备类型错误,支持：剑/枪/刀/布衣/铠甲/手镯等");
        var tier = config.ForgeTiers.Tiers.FirstOrDefault(t =>
            p.Level >= t.MinLevel && p.Level <= t.MaxLevel) ??
            config.ForgeTiers.Tiers.FirstOrDefault(t =>
                realm.MinLevel >= t.MinLevel && realm.MaxLevel <= t.MaxLevel);
        if (tier is null) return (false, "该等级无装备锻造区间");
        if (p.Level < realm.MinLevel)
            return (false, $"需要境界{realm.Name} Lv.{realm.MinLevel}+");
        if (!TrySpendEnergy(p, config.LifeSkills.EnergyCostForge))
            return (false, "精力不足");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var cost = new Dictionary<string, int> { [tier.BaseOre] = tier.BaseOreCost };
        foreach (var o in tier.Ores.Take(1))
            cost[o.Key] = o.Cost;
        foreach (var (k, v) in cost)
        {
            if (InventoryHelper.Get(inv, k) < v)
                return (false, $"❌你的【{config.GetItemName(k)}】数量不足,可前往挖矿区域采掘");
        }
        InventoryHelper.TryConsume(inv, cost);
        var success = Random.Shared.NextDouble() < 0.55 + p.ForgeLevel * 0.005;
        if (!success)
        {
            InventoryHelper.Add(inv, "feitie", tier.MinLevel >= 200 ? 50 : 10);
            InventoryHelper.Save(p, inv);
            p.ForgeExp += tier.MinLevel >= 200 ? 50 : 10;
            TryLevelSkill(p, forge: true);
            await db.SaveChangesAsync(cancellationToken);
            return (true, "很遗憾，打造失败，请再接再厉。\n获得废铁×10\n提升锻造等级可提升成功率");
        }
        var atk = Math.Max(10, realm.MinLevel * 2);
        var def = Math.Max(8, realm.MinLevel);
        var equip = new { name = $"{realm.Name}·{slotType}", attack = slot == "weapon" ? atk : 0, defense = slot == "armor" ? def : 0, realm = realm.Name };
        var json = JsonSerializer.Serialize(equip, JsonOpts);
        if (slot == "weapon") p.EquippedWeaponJson = json;
        else p.EquippedArmorJson = json;
        p.ForgeExp += tier.MinLevel >= 200 ? 40 : 15;
        TryLevelSkill(p, forge: true);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        var grade = Random.Shared.NextDouble() > 0.7 ? "A" : "B";
        return (true, $"""
            🆗锻造成功【{realm.Name}·{slotType}】
            ⭐评级:{grade}
            🗡攻击:{(slot == "weapon" ? atk : 0)}
            🛡防御:{(slot == "armor" ? def : 0)}
            🔝锻造经验+{p.ForgeExp}
            🍫扣除精力:{config.LifeSkills.EnergyCostForge}
            """);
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
        return (true, await FormatMiningAreasAsync(wxId, cancellationToken));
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
        return (true, await FormatHerbAreasAsync(wxId, cancellationToken));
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
        var now = DateTimeOffset.UtcNow.ToLocalTime();
        return (true, $"""
            ⛏已成功开始挖矿
            🕐开始时间：{now:HH:mm}
            🆙当前延时令牌：0个，最长挖矿{config.LifeSkills.MaxAfkHours}小时

            🔍发送【状态】查看当前状态
            ⏸发送【结束挖矿】停止挖矿
            """);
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
        var now = DateTimeOffset.UtcNow.ToLocalTime();
        return (true, $"""
            🌿已成功开始采药
            🕐开始时间：{now:HH:mm}
            🆙当前延时令牌：0个，最长采药{config.LifeSkills.MaxAfkHours}小时

            🔍发送【状态】查看当前状态
            ⏸发送【结束采药】停止采药
            """);
    }

    public Task<(bool Ok, string Reply)> EndMineAfkAsync(string wxId, CancellationToken cancellationToken) =>
        EndGatherAfkAsync(wxId, "挖矿", cancellationToken);

    public Task<(bool Ok, string Reply)> EndHerbAfkAsync(string wxId, CancellationToken cancellationToken) =>
        EndGatherAfkAsync(wxId, "采药", cancellationToken);

    public async Task<(bool Ok, string? Reply)> TryAutoSettleGatherAsync(
        string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null || p.AfkStartedAt is null || p.AfkType is not ("挖矿" or "采药"))
            return (false, null);
        var (ok, reply) = await EndGatherAfkAsync(wxId, p.AfkType, cancellationToken);
        return (ok, reply);
    }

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
            return (false, type == "挖矿" ? "挖矿已结束,时间不足1分钟,无法获得奖励" : "采药已结束,时间不足1分钟,无法获得奖励");
        }
        var hours = elapsed.TotalHours;
        var areaId = p.AfkMapId ?? 1;
        GatheringArea? area = type == "挖矿"
            ? config.Mining.Areas.FirstOrDefault(a => a.Id == areaId)
            : config.Herbs.Areas.FirstOrDefault(a => a.Id == areaId);
        if (area is null) return (false, "区域数据异常");

        var inv = InventoryHelper.Parse(p.InventoryJson);
        var materialLines = new List<string>();
        foreach (var d in area.Drops.Where(x => x.PerHour))
        {
            var count = hours < 1 ? 0 : (int)(Random.Shared.Next(d.Min, d.Max + 1) * hours);
            if (count > 0)
            {
                InventoryHelper.Add(inv, d.Item, count);
                materialLines.Add($"{type switch { "挖矿" => "🪨", _ => "🌿" }}获得{config.GetItemName(d.Item)}：{count}");
            }
        }
        var gatherExp = type == "挖矿"
            ? (int)(config.LifeSkills.MineExpPerHour * hours)
            : (int)(config.LifeSkills.HerbExpPerHour * hours);
        if (type == "挖矿")
        {
            p.MineExp += gatherExp;
            TryLevelSkill(p, isMine: true);
        }
        else
        {
            p.HerbExp += gatherExp;
            TryLevelSkill(p, isMine: false);
        }
        var cultBase = (long)(p.Level * 80 * hours);
        var cultBonus = cultBase / 5;
        var insightBase = type == "采药" ? (long)(p.Level * 40 * hours) : 0;
        var stones = (long)(p.Level * 12 * hours);
        var petExp = (long)(gatherExp * 0.5);
        p.Cultivation += cultBase + cultBonus;
        if (insightBase > 0) p.Insight += insightBase;
        p.SpiritStones += stones;
        InventoryHelper.Save(p, inv);
        ClearAfk(p);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        var matText = materialLines.Count > 0 ? string.Join("\n", materialLines) : "（不足1小时无材料掉落）";
        return (true, AfkRewardFormatter.FormatGatherSettlement(
            type, elapsed, cultBase, cultBonus, insightBase, 0, stones, matText, gatherExp,
            hours >= 1 ? "心法残卷×1" : null, (int)petExp));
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
