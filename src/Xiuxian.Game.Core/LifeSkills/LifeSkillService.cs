using System.Text;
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
    private const int TimedGatherHours = 12;
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public async Task<string> FormatLifeSkillsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var life = config.LifeSkills;
        var flags = PlayerFlagsHelper.Load(p);
        return $"""
            @{DisplayName(p)}
            ====⛏挖矿等级：{p.MineLevel} ⛏====
            攻击+{p.MineLevel * life.MineAttackPerLevel}  经验值:{p.MineExp}/{ExpNeed(p.MineLevel)}
            水晶加成：{p.MineLevel * life.MineBonusPercentPerLevel}%  
            ====🌿采药等级：{p.HerbLevel}🌿====
            防御+{p.HerbLevel * life.HerbDefensePerLevel}  经验值:{p.HerbExp}/{ExpNeed(p.HerbLevel)}
            仙草加成：{p.HerbLevel * life.HerbBonusPercentPerLevel}%  
            ====🔨锻造等级：{p.ForgeLevel}🔨====
            生命+{p.ForgeLevel * life.ForgeHpPerLevel}  经验值:{p.ForgeExp}/{ExpNeed(p.ForgeLevel)}
            锻造成功率加成：{p.ForgeLevel * life.ForgeSuccessPercentPerLevel:F1}%+0%
            强化成功率加成：{p.ForgeLevel * life.ForgeEnhancePercentPerLevel:F1}%+0%
            锻造鼎：{life.DefaultForgeCauldronName}
            ====⚗炼丹等级：{p.AlchemyLevel}⚗====
            经验值:{p.AlchemyExp}/{ExpNeed(p.AlchemyLevel)}
            炼丹成功率加成：{p.AlchemyLevel * life.AlchemySuccessPercentPerLevel:F1}%+0%
            双倍丹药率：{p.AlchemyLevel * life.AlchemyDoublePercentPerLevel:F1}%+0%
            炼丹炉：{life.DefaultAlchemyFurnaceName}
            ====🎣钓鱼等级：{flags.FishingLevel}🎣====
            经验值:{flags.FishingExp}/{ExpNeed(flags.FishingLevel)}
            钓鱼成功率加成：{life.FishingSuccessPercentPerLevel:F1}%+{life.FishingEquipmentSuccessBonusPercent}%
            钓竿：{life.DefaultFishingRodName}
            ===============
            🍫精力:{p.Energy}/{GetMaxEnergy(p)}
            ===============
            【挖矿区域】查看可挖矿区域
            【采药区域】查看可采药区域
            【锻造背包】查看详细背包
            【丹药背包】查看合成公式
            """;
    }

    public async Task<string> FormatMiningAreasAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var sb = new StringBuilder();
        sb.AppendLine($"@{DisplayName(p)}");
        sb.AppendLine("====⛏采矿区域⛏====");
        foreach (var a in GetMineAreas())
        {
            sb.AppendLine($"{a.Id}.{a.Name}");
            sb.AppendLine($"需等级（{a.MinLevel}）采矿等级：{a.MinSkillLevel}");
            sb.AppendLine(a.Hint);
            sb.AppendLine();
        }
        sb.AppendLine("=================");
        sb.AppendLine("发送【移动挖矿#编号】进入地图");
        return sb.ToString().TrimEnd();
    }

    public async Task<string> FormatHerbAreasAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var sb = new StringBuilder();
        sb.AppendLine($"@{DisplayName(p)}");
        sb.AppendLine("====⛏采药区域⛏====");
        foreach (var a in GetHerbAreas())
        {
            sb.AppendLine($"{a.Id}.{a.Name}");
            sb.AppendLine($"需等级（{a.MinLevel}）采药等级：{a.MinSkillLevel}");
            sb.AppendLine($"出现:{a.Hint}");
            sb.AppendLine();
        }
        sb.AppendLine("=================");
        sb.AppendLine("发送【移动采药#编号】进入地图");
        return sb.ToString().TrimEnd();
    }

    public async Task<(bool Ok, string Reply)> MoveMineAreaAsync(string wxId, int areaId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (p.AfkType == "采药") return (false, $"@{DisplayName(p)}\n❌你正在采药中,请先结束采药再前往挖矿地图");
        if (!string.IsNullOrEmpty(p.AfkType)) return (false, $"@{DisplayName(p)}\n❌请先结束{p.AfkType}状态");
        var area = GetMineAreas().FirstOrDefault(x => x.Id == areaId);
        if (area is null) return (false, $"@{DisplayName(p)}\n❌该区域不存在");
        if (p.Level < area.MinLevel) return (false, $"@{DisplayName(p)}\n❌修为等级不够，无法到达");
        if (p.MineLevel < area.MinSkillLevel) return (false, $"@{DisplayName(p)}\n❌采矿等级不够，无法到达");
        p.CurrentMineAreaId = areaId;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, FormatMineAreaDetail(p, area));
    }

    public async Task<(bool Ok, string Reply)> MoveHerbAreaAsync(string wxId, int areaId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (p.AfkType == "采药") return (false, $"@{DisplayName(p)}\n❌请先结束采药状态! 再进行移动地图");
        if (!string.IsNullOrEmpty(p.AfkType)) return (false, $"@{DisplayName(p)}\n❌请先结束{p.AfkType}状态");
        var area = GetHerbAreas().FirstOrDefault(x => x.Id == areaId);
        if (area is null) return (false, $"@{DisplayName(p)}\n❌该区域不存在");
        if (p.Level < area.MinLevel) return (false, $"@{DisplayName(p)}\n❌修为等级不够，无法到达");
        if (p.HerbLevel < area.MinSkillLevel) return (false, $"@{DisplayName(p)}\n❌采药等级不够，无法到达");
        p.CurrentHerbAreaId = areaId;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, FormatHerbAreaDetail(p, area));
    }

    public Task<(bool Ok, string Reply)> MineOnceAsync(string wxId, int slot, CancellationToken cancellationToken = default) =>
        TimedGatherInteractAsync(wxId, "挖矿", slot, cancellationToken);

    public Task<(bool Ok, string Reply)> HerbOnceAsync(string wxId, int slot, CancellationToken cancellationToken = default) =>
        TimedGatherInteractAsync(wxId, "采药", slot, cancellationToken);

    public async Task<string> FormatAlchemyBagAsync(string wxId, int page, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        if (page > config.LifeSkills.MaxAlchemyBagPage)
            return $"@{DisplayName(p)}\n{Err("alchemyBagPageMax", "丹药背包最多为{0}", config.LifeSkills.MaxAlchemyBagPage)}";
        page = Math.Clamp(page, 1, config.LifeSkills.MaxAlchemyBagPage);
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var daily = ParseDaily(p.PillDailyJson);
        var pageSize = Math.Max(1, config.LifeSkills.AlchemyBagPageSize);
        var recipes = GetAlchemy().Skip((page - 1) * pageSize).Take(pageSize).ToList();
        var sb = new StringBuilder();
        sb.AppendLine($"@{DisplayName(p)}");
        sb.AppendLine("=====🧙丹药背包🧙=====");
        foreach (var r in recipes)
        {
            sb.Append($"🧉{r.Id}.{r.Name}:{InventoryHelper.Get(inv, r.Output)}个");
            if (!string.IsNullOrWhiteSpace(r.EffectText)) sb.Append($"  {r.EffectText}");
            sb.AppendLine();
            foreach (var (key, need) in r.Cost)
            {
                var icon = key is "lingcao" or "xiancao" ? "🌿" : "💐";
                sb.AppendLine($"{icon}{ItemName(key)}[{InventoryHelper.Get(inv, key)}/{need}]");
            }
            if (r.DailyLimit < 99)
                sb.AppendLine($"♻已使用[{daily.GetValueOrDefault(r.Output)}/{r.DailyLimit}]");
            sb.AppendLine("-----------------------");
        }
        sb.AppendLine("=================");
        if (page < config.LifeSkills.MaxAlchemyBagPage) sb.AppendLine($"【丹药背包#{page + 1}】进行翻页");
        sb.AppendLine(Text("alchemyBagFooter", "【炼丹#编号】进行炼丹\n【批量炼丹#编号#数量】进行批量炼丹\n【丹药】快速查看已有丹药\n【丹药#编号】使用丹药\n【丹药#编号#数量】批量使用丹药"));
        return sb.ToString().TrimEnd();
    }

    public async Task<string> FormatMyPillsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var lines = GetAlchemy().Where(r => InventoryHelper.Get(inv, r.Output) > 0)
            .Select(r => $"{r.Id}.{r.Name}:{InventoryHelper.Get(inv, r.Output)}个");
        var body = lines.Any() ? string.Join("\n", lines) : "暂无丹药";
        return $"@{DisplayName(p)}\n=====🧙我的丹药🧙=====\n{body}\n=================\n【丹药背包】查看配方";
    }

    public Task<(bool Ok, string Reply)> AlchemyAsync(string wxId, int recipeId, CancellationToken cancellationToken = default) =>
        BatchAlchemyAsync(wxId, recipeId, 1, cancellationToken);

    public async Task<(bool Ok, string Reply)> BatchAlchemyAsync(string wxId, int recipeId, int count, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        count = Math.Clamp(count, 1, 999);
        var recipe = GetAlchemy().FirstOrDefault(x => x.Id == recipeId);
        if (recipe is null) return (false, $"@{DisplayName(p)}\n❌配方不存在");
        if (p.AlchemyLevel < recipe.MinLevel) return (false, $"@{DisplayName(p)}\n❌炼丹等级需{recipe.MinLevel}");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var success = 0;
        var failed = 0;
        var doubled = 0;
        var energyCost = config.LifeSkills.EnergyCostAlchemy;
        for (var i = 0; i < count; i++)
        {
            if (p.Energy < energyCost) break;
            if (!HasCost(inv, recipe.Cost)) break;
            var rate = Math.Min(recipe.CapPct, recipe.BasePct + p.AlchemyLevel * config.LifeSkills.AlchemySuccessPercentPerLevel) / 100.0;
            var ok = Random.Shared.NextDouble() < rate;
            if (ok)
            {
                InventoryHelper.TryConsume(inv, recipe.Cost);
                p.Energy -= energyCost;
                success++;
                var add = recipe.Count;
                var doubleRate = p.AlchemyLevel * config.LifeSkills.AlchemyDoublePercentPerLevel / 100.0;
                if (Random.Shared.NextDouble() < doubleRate)
                {
                    add += recipe.Count;
                    doubled++;
                }
                InventoryHelper.Add(inv, recipe.Output, add);
                AddSkillExp(p, "alchemy", AlchemyExp(recipe));
            }
            else
            {
                failed++;
                InventoryHelper.Add(inv, "feidan", 1);
                AddSkillExp(p, "alchemy", Math.Max(1, AlchemyExp(recipe) / 3));
            }
        }
        if (success == 0 && failed == 0) return (false, $"@{DisplayName(p)}\n❌所需药材不足");
        InventoryHelper.Save(p, inv);
        await db.SaveChangesAsync(cancellationToken);
        await daily.RecordTaskAsync(wxId, "alchemy", success + failed, cancellationToken);
        for (var i = 0; i < success + failed; i++) await runRing.RecordAlchemyAsync(wxId, cancellationToken);
        return (true, $"@{DisplayName(p)}\n⚗炼丹完成【{recipe.Name}】\n✅成功:{success}次  ❌失败:{failed}次\n🎲触发双倍:{doubled}次\n🍫剩余精力:{p.Energy}/{GetMaxEnergy(p)}");
    }

    public async Task<string> FormatForgeBagAsync(string wxId, int page = 1, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        if (page > config.LifeSkills.MaxForgeBagPage)
            return $"@{DisplayName(p)}\n{Err("forgeBagPageMax", "锻造背包存在最大为锻造背包#{0}", config.LifeSkills.MaxForgeBagPage)}";
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (page == 4)
        {
            return $"""
                @{DisplayName(p)}
                =====🧙锻造背包🧙=====
                🧙‍♂261级-270级
                💠玄铁[{InventoryHelper.Get(inv, "xuantie")}/1500]
                🪨龙血晶[{InventoryHelper.Get(inv, "longxuejing")}/11]
                🪨紫幽冥晶[{InventoryHelper.Get(inv, "ziyoumingjing")}/11]
                🪨虚空陨铁[{InventoryHelper.Get(inv, "xukongyuntie")}/11]
                -----------------------
                🧙‍♂271级
                💠玄铁[{InventoryHelper.Get(inv, "xuantie")}/1800]
                🪨混沌神石[{InventoryHelper.Get(inv, "hundunshenshi")}/13]
                🪨九霄龙玉[{InventoryHelper.Get(inv, "jiuxiaolongyu")}/13]
                🪨时空胶囊[{InventoryHelper.Get(inv, "shikongjiaonang")}/13]
                🪨五彩神石[{InventoryHelper.Get(inv, "wucaishenshi")}/13]
                -----------------------
                🧙‍♂法宝
                💠玄铁[{InventoryHelper.Get(inv, "xuantie")}/2000]
                🪨七彩神石[{InventoryHelper.Get(inv, "qicaishenshi")}/16]
                🪨先天息壤[{InventoryHelper.Get(inv, "xiantianxirang")}/16]
                🪨元素晶矿[{InventoryHelper.Get(inv, "yuansujingkuang")}/16]
                =================
                【锻造背包#4】翻页（4/4）
                【锻造#境界#装备类型】如【锻造#91#剑】
                """;
        }
        var ranges = page switch
        {
            1 => "1级-90级",
            2 => "91级-170级",
            _ => "171级-260级"
        };
        return $"@{DisplayName(p)}\n=====🧙锻造背包🧙=====\n🧙‍♂{ranges}\n💠玄铁[{InventoryHelper.Get(inv, "xuantie")}/按装备阶级消耗]\n=================\n【锻造背包#{page + 1}】翻页（{page}/4）\n【锻造#境界#装备类型】如【锻造#91#剑】";
    }

    public async Task<(bool Ok, string Reply)> ForgeAsync(string wxId, int recipeId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        return await ForgeByRealmSlotAsync(wxId, recipeId.ToString(), "剑", cancellationToken);
    }

    public async Task<(bool Ok, string Reply)> ForgeByRealmSlotAsync(string wxId, string realmKey, string slotType, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (!TrySpendEnergy(p, config.LifeSkills.EnergyCostForge)) return (false, $"@{DisplayName(p)}\n❌精力不足");
        AddSkillExp(p, "forge", config.LifeSkills.ForgeExpPerCraft);
        await db.SaveChangesAsync(cancellationToken);
        await daily.RecordTaskAsync(wxId, "forge", 1, cancellationToken);
        await runRing.RecordForgeAsync(wxId, cancellationToken);
        return (true, $"@{DisplayName(p)}\n🔨锻造完成，锻造经验+{config.LifeSkills.ForgeExpPerCraft}\n当前锻造等级:{p.ForgeLevel}");
    }

    public async Task<(bool Ok, string Reply)> UsePillAsync(string wxId, int recipeId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var recipe = GetAlchemy().FirstOrDefault(x => x.Id == recipeId);
        if (recipe is null) return (false, $"@{DisplayName(p)}\n❌丹药编号无效");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (InventoryHelper.Get(inv, recipe.Output) < 1) return (false, $"@{DisplayName(p)}\n❌背包中没有该丹药");
        var used = ParseDaily(p.PillDailyJson);
        if (used.GetValueOrDefault(recipe.Output) >= recipe.DailyLimit)
            return (false, $"@{DisplayName(p)}\n❌今日服用已达上限");
        inv[recipe.Output]--;
        used[recipe.Output] = used.GetValueOrDefault(recipe.Output) + 1;
        ApplyPill(p, recipe);
        InventoryHelper.Save(p, inv);
        p.PillDailyJson = JsonSerializer.Serialize(used, JsonOpts);
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"@{DisplayName(p)}\n🧉服用【{recipe.Name}】成功（今日{used[recipe.Output]}/{recipe.DailyLimit}）");
    }

    public Task<(bool Ok, string Reply)> StartMineAfkAsync(string wxId, CancellationToken cancellationToken = default) =>
        TimedGatherInteractAsync(wxId, "挖矿", null, cancellationToken);

    public Task<(bool Ok, string Reply)> StartHerbAfkAsync(string wxId, CancellationToken cancellationToken = default) =>
        TimedGatherInteractAsync(wxId, "采药", null, cancellationToken);

    public Task<(bool Ok, string Reply)> EndMineAfkAsync(string wxId, CancellationToken cancellationToken = default) =>
        TimedGatherClaimAsync(wxId, "挖矿", cancellationToken);

    public Task<(bool Ok, string Reply)> EndHerbAfkAsync(string wxId, CancellationToken cancellationToken = default) =>
        TimedGatherClaimAsync(wxId, "采药", cancellationToken);

    public async Task<(bool Ok, string? Reply)> TryAutoSettleGatherAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, null);
        var flags = PlayerFlagsHelper.Load(p);
        var state = flags.TimedMine ?? flags.TimedHerb;
        if (state is null || state.Claimed) return (false, null);
        if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() < state.EndAtUnix) return (false, null);
        var type = flags.TimedMine is not null ? "挖矿" : "采药";
        var (ok, reply) = await TimedGatherClaimAsync(wxId, type, cancellationToken);
        return (ok, reply);
    }

    public async Task<(bool Ok, string Reply)> GmSetLifeSkillAsync(string wxId, string skillName, int level, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        level = Math.Clamp(level, 1, Math.Max(1, config.LifeSkills.MaxSkillLevel));
        switch (skillName)
        {
            case "采药": p.HerbLevel = level; p.HerbExp = 0; break;
            case "采矿":
            case "挖矿": p.MineLevel = level; p.MineExp = 0; break;
            case "锻造": p.ForgeLevel = level; p.ForgeExp = 0; break;
            case "炼丹": p.AlchemyLevel = level; p.AlchemyExp = 0; break;
            default: return (false, $"@{DisplayName(p)}\n❌生活技能不存在");
        }
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"@{DisplayName(p)}\n✅已设置{skillName}等级为{level}");
    }

    public async Task<(bool Ok, string Reply)> GmSetGatherStartedAsync(string wxId, string type, TimeSpan elapsed, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (type is not ("采药" or "挖矿")) return (false, $"@{DisplayName(p)}\n❌只支持采药或挖矿");
        p.AfkType = type;
        p.AfkMapId = type == "采药" ? p.CurrentHerbAreaId : p.CurrentMineAreaId;
        p.AfkStartedAt = DateTimeOffset.UtcNow - elapsed;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"@{DisplayName(p)}\n✅已模拟{type}状态，已持续{FormatDuration(elapsed)}");
    }

    public async Task<(bool Ok, string Reply)> GmGatherInstantAsync(string wxId, string type, int slot, int hours, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        hours = Math.Clamp(hours, 1, config.LifeSkills.MaxAfkHours);
        var all = type == "采药"
            ? GetHerbAreas().SelectMany(a => a.Drops.Select(d => (Area: a, Drop: d))).ToList()
            : GetMineAreas().SelectMany(a => a.Drops.Select(d => (Area: a, Drop: d))).ToList();
        var entry = all.FirstOrDefault(x => x.Drop.No == slot);
        if (entry.Drop is null) return (false, $"@{DisplayName(p)}\n❌编号不存在");
        var level = type == "采药" ? p.HerbLevel : p.MineLevel;
        var amount = hours * MaterialYieldPerHour(level, entry.Drop.Grade);
        var exp = hours * GatherExpPerHour(level);
        var inv = InventoryHelper.Parse(p.InventoryJson);
        InventoryHelper.Add(inv, entry.Drop.Key, amount);
        if (type == "采药") AddSkillExp(p, "herb", exp);
        else AddSkillExp(p, "mine", exp);
        InventoryHelper.Save(p, inv);
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"@{DisplayName(p)}\n✅GM{type}速成完成\n⛏采集获得{entry.Drop.Name} ×{amount}\n🎓{type}经验 + {exp}");
    }

    private async Task<(bool Ok, string Reply)> TimedGatherInteractAsync(
        string wxId, string type, int? slot, CancellationToken cancellationToken)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (PlayerFlagsHelper.IsGm(p) && slot is int gmSlot)
            return await GmGatherInstantAsync(wxId, type, gmSlot, TimedGatherHours, cancellationToken);

        var flags = PlayerFlagsHelper.Load(p);
        var other = type == "采药" ? flags.TimedMine : flags.TimedHerb;
        if (other is not null && !other.Claimed)
            return (false, $"@{DisplayName(p)}\n❌请先完成进行中的{(type == "采药" ? "挖矿" : "采药")}任务");

        var nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var active = type == "采药" ? flags.TimedHerb : flags.TimedMine;
        if (active is not null && !active.Claimed)
        {
            if (nowUnix < active.EndAtUnix)
            {
                var remain = TimeSpan.FromSeconds(active.EndAtUnix - nowUnix);
                return (false, $"@{DisplayName(p)}\n⏳{type}进行中，剩余 {FormatDuration(remain)}，完成后再次发送领取");
            }
            return await TimedGatherClaimAsync(wxId, type, cancellationToken);
        }

        var areaId = type == "采药" ? p.CurrentHerbAreaId : p.CurrentMineAreaId;
        var areas = type == "采药" ? GetHerbAreas() : GetMineAreas();
        var area = areas.FirstOrDefault(x => x.Id == areaId) ?? areas.FirstOrDefault();
        if (area is null) return (false, $"@{DisplayName(p)}\n❌请先【移动{type}#编号】");
        if (slot is int s)
        {
            var drop = area.Drops.FirstOrDefault(d => d.No == s);
            if (drop is null) return (false, $"@{DisplayName(p)}\n❌编号不存在");
        }

        var energyCost = type == "采药" ? config.LifeSkills.EnergyCostHerbPerAction : config.LifeSkills.EnergyCostMinePerAction;
        if (!TrySpendEnergy(p, energyCost))
            return (false, $"@{DisplayName(p)}\n❌精力不足");

        ClearAfk(p);
        var started = new TimedLifeSkillState
        {
            ActivityType = type,
            AreaId = area.Id,
            SlotNo = slot,
            StartAtUnix = nowUnix,
            EndAtUnix = nowUnix + (long)TimeSpan.FromHours(TimedGatherHours).TotalSeconds,
            Claimed = false
        };
        if (type == "采药") flags.TimedHerb = started;
        else flags.TimedMine = started;
        PlayerFlagsHelper.Save(p, flags);
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"@{DisplayName(p)}\n✅已开始{type}，已消耗精力{energyCost}，{TimedGatherHours} 小时后可领取\n发送【结束{type}】或再次【{type}】领取");
    }

    private async Task<(bool Ok, string Reply)> TimedGatherClaimAsync(string wxId, string type, CancellationToken cancellationToken)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var flags = PlayerFlagsHelper.Load(p);
        var timed = type == "采药" ? flags.TimedHerb : flags.TimedMine;
        if (timed is null)
            return (false, $"@{DisplayName(p)}\n❌当前没有可领取的{type}收益");
        if (timed.Claimed)
            return (false, $"@{DisplayName(p)}\n❌{type}收益已领取，请重新开始");
        var nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (nowUnix < timed.EndAtUnix)
        {
            var remain = TimeSpan.FromSeconds(timed.EndAtUnix - nowUnix);
            return (false, $"@{DisplayName(p)}\n⏳尚未完成，剩余 {FormatDuration(remain)}");
        }

        timed.Claimed = true;
        PlayerFlagsHelper.Save(p, flags);

        var fullHours = TimedGatherHours;
        var skillLevel = type == "采药" ? p.HerbLevel : p.MineLevel;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var baseKey = type == "采药" ? "lingcao" : "xuantie";
        var baseName = type == "采药" ? "灵草" : "玄铁";
        var baseYield = fullHours * BaseYieldPerHour(skillLevel);
        if (baseYield > 0) InventoryHelper.Add(inv, baseKey, baseYield);
        var areas = type == "采药" ? GetHerbAreas() : GetMineAreas();
        var area = areas.FirstOrDefault(x => x.Id == timed.AreaId);
        var materialText = "未获得材料";
        if (area is not null)
        {
            if (timed.SlotNo is int slotNo)
            {
                var drop = area.Drops.FirstOrDefault(d => d.No == slotNo);
                if (drop is not null)
                {
                    var amount = fullHours * MaterialYieldPerHour(skillLevel, drop.Grade);
                    InventoryHelper.Add(inv, drop.Key, amount);
                    materialText = $"{drop.Name}×{amount}";
                }
            }
            else if (area.Drops.Count > 0)
            {
                var amount = fullHours * MaterialYieldPerHour(skillLevel, area.Drops[0].Grade);
                foreach (var d in area.Drops)
                    InventoryHelper.Add(inv, d.Key, amount);
                materialText = string.Join("、", area.Drops.Select(d => $"{d.Name}×{amount}"));
            }
        }

        var exp = GatherExpPerHour(skillLevel) * fullHours;
        if (type == "采药") AddSkillExp(p, "herb", exp);
        else AddSkillExp(p, "mine", exp);
        var elapsed = TimeSpan.FromHours(fullHours);
        var cultBase = (long)(p.Level * 80L * elapsed.TotalHours);
        var insightBase = type == "采药" ? (long)(p.Level * 40L * elapsed.TotalHours) : 0;
        var stones = (long)(p.Level * 12L * elapsed.TotalHours);
        p.Cultivation += cultBase;
        p.Insight += insightBase;
        p.SpiritStones += stones;
        InventoryHelper.Save(p, inv);
        if (type == "采药") flags.TimedHerb = null;
        else flags.TimedMine = null;
        PlayerFlagsHelper.Save(p, flags);
        ClearAfk(p);
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"""
            @{DisplayName(p)}
            ✅{type}收益已领取（{TimedGatherHours}小时）
            🧘🏻‍♂获得修为：{cultBase}
            🧠获得感悟：{insightBase}
            🟨获得灵石：{stones}
            🌿获得{baseName}：{baseYield}
            👜获得材料：{materialText}
            🎓{type}经验+{exp}
            """);
    }

    private async Task<(bool Ok, string Reply)> EndGatherAfkAsync(string wxId, string type, CancellationToken cancellationToken)
    {
        var p = await RequirePlayer(wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (p.AfkType != type || p.AfkStartedAt is null) return (false, $"@{DisplayName(p)}\n❌当前未在{type}");
        var elapsed = DateTimeOffset.UtcNow - p.AfkStartedAt.Value;
        if (elapsed > TimeSpan.FromHours(config.LifeSkills.MaxAfkHours)) elapsed = TimeSpan.FromHours(config.LifeSkills.MaxAfkHours);
        var fullHours = Math.Min(config.LifeSkills.MaxAfkHours, Math.Max(0, (int)Math.Floor(elapsed.TotalHours)));
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var skillLevel = type == "采药" ? p.HerbLevel : p.MineLevel;
        var baseKey = type == "采药" ? "lingcao" : "xuantie";
        var baseName = type == "采药" ? "灵草" : "玄铁";
        var baseYield = fullHours * BaseYieldPerHour(skillLevel);
        if (baseYield > 0) InventoryHelper.Add(inv, baseKey, baseYield);
        var area = type == "采药"
            ? GetHerbAreas().FirstOrDefault(x => x.Id == (p.AfkMapId ?? p.CurrentHerbAreaId))
            : GetMineAreas().FirstOrDefault(x => x.Id == (p.AfkMapId ?? p.CurrentMineAreaId));
        var materialText = "未获得材料";
        if (area is not null && fullHours > 0)
        {
            var amount = fullHours * MaterialYieldPerHour(skillLevel, area.Drops.First().Grade);
            foreach (var d in area.Drops)
                InventoryHelper.Add(inv, d.Key, amount);
            materialText = string.Join("、", area.Drops.Select(d => $"{d.Name}×{amount}"));
        }
        var exp = GatherExpPerHour(skillLevel) * Math.Max(1, fullHours);
        if (type == "采药") AddSkillExp(p, "herb", exp);
        else AddSkillExp(p, "mine", exp);
        var cultBase = (long)(p.Level * 80L * elapsed.TotalHours);
        var insightBase = type == "采药" ? (long)(p.Level * 40L * elapsed.TotalHours) : 0;
        var stones = (long)(p.Level * 12L * elapsed.TotalHours);
        p.Cultivation += cultBase;
        p.Insight += insightBase;
        p.SpiritStones += stones;
        InventoryHelper.Save(p, inv);
        ClearAfk(p);
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"""
            @{DisplayName(p)}
            ⏹结束{type}，{type}{FormatDuration(elapsed)}
            🧘🏻‍♂获得修为：{cultBase}
            🧠获得感悟：{insightBase}
            🟨获得灵石：{stones}
            🌿获得{baseName}：{baseYield}
            👜获得材料：{materialText}
            🎓{type}经验+{exp}
            """);
    }

    private string FormatHerbAreaDetail(PlayerEntity p, GatherAreaDef area)
    {
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var sb = new StringBuilder();
        sb.AppendLine($"@{DisplayName(p)}");
        sb.AppendLine($"====⛏{area.Name}⛏====");
        sb.AppendLine($"{area.YieldLabel}:{area.YieldPerHour}/小时");
        sb.AppendLine();
        string? group = null;
        foreach (var d in area.Drops)
        {
            if (group != d.Group)
            {
                if (area.UseSeparators) sb.AppendLine("-----------------");
                sb.AppendLine(d.Group);
                group = d.Group;
            }
            sb.AppendLine($"{d.No}.{d.Name}:{InventoryHelper.Get(inv, d.Key)}个");
        }
        sb.AppendLine("=================");
        sb.AppendLine("【采药#编号】挖掘对应编号的药材");
        return sb.ToString().TrimEnd();
    }

    private string FormatMineAreaDetail(PlayerEntity p, GatherAreaDef area)
    {
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var sb = new StringBuilder();
        sb.AppendLine($"@{DisplayName(p)}");
        sb.AppendLine($"====⛏{area.Name}⛏====");
        sb.AppendLine($"{area.YieldLabel}：{area.YieldPerHour}/小时");
        sb.AppendLine();
        foreach (var d in area.Drops)
        {
            sb.AppendLine($"{d.No}.{d.Name}:{InventoryHelper.Get(inv, d.Key)}个");
            sb.AppendLine(d.Group);
            sb.AppendLine();
        }
        sb.AppendLine("=================");
        sb.AppendLine("发送【挖矿#编号】挖掘对应编号的矿石");
        return sb.ToString().TrimEnd();
    }

    private string StartText(PlayerEntity p, string type)
    {
        var now = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(8));
        var maxHours = Math.Max(1, config.LifeSkills.MaxAfkHours);
        return $"""
            @{DisplayName(p)}
            ✅已成功开始{type}
            🕐开始时间：{now:HH:mm}
            🆙当前延时令牌：0个，最长{type}{maxHours}小时

            🔍发送【状态】查看当前状态
            ⏸发送【结束{type}】停止{type}
            """;
    }

    private static void ApplyPill(PlayerEntity p, AlchemyDef r)
    {
        switch (r.Effect)
        {
            case "con": p.PotConstitution += r.Id >= 27 ? 3 : 1; break;
            case "str": p.PotStrength += r.Id >= 28 ? 3 : 1; break;
            case "end": p.PotEndurance += r.Id >= 29 ? 3 : 1; break;
            case "agi": p.PotAgility += r.Id >= 30 ? 3 : 1; break;
            case "potential": p.UnallocatedPotential += r.Id == 31 ? 10 : 2; break;
            case "level": p.Level += 1; break;
        }
    }

    private static bool HasCost(Dictionary<string, int> inv, Dictionary<string, int> cost) =>
        cost.All(x => InventoryHelper.Get(inv, x.Key) >= x.Value);

    private void AddSkillExp(PlayerEntity p, string skill, int exp)
    {
        switch (skill)
        {
            case "mine": p.MineExp = AddExp(p.MineLevel, p.MineExp, exp, out var ml); p.MineLevel = ml; break;
            case "herb": p.HerbExp = AddExp(p.HerbLevel, p.HerbExp, exp, out var hl); p.HerbLevel = hl; break;
            case "forge": p.ForgeExp = AddExp(p.ForgeLevel, p.ForgeExp, exp, out var fl); p.ForgeLevel = fl; break;
            case "alchemy": p.AlchemyExp = AddExp(p.AlchemyLevel, p.AlchemyExp, exp, out var al); p.AlchemyLevel = al; break;
        }
    }

    private int AddExp(int level, int current, int add, out int newLevel)
    {
        var maxLevel = Math.Max(1, config.LifeSkills.MaxSkillLevel);
        newLevel = Math.Clamp(level, 1, maxLevel);
        if (newLevel >= maxLevel) return 0;
        current += add;
        while (newLevel < maxLevel && current >= ExpNeed(newLevel))
        {
            current -= ExpNeed(newLevel);
            newLevel++;
        }
        return newLevel >= maxLevel ? 0 : current;
    }

    private int ExpNeed(int level)
    {
        var life = config.LifeSkills;
        var maxLevel = Math.Max(1, life.MaxSkillLevel);
        if (level >= maxLevel) return life.SkillExpAfterMax;
        if (level <= 1) return life.SkillExpLevel1;
        if (level >= 99) return life.SkillExpLevel99;
        var decade = (level - 1) / 10;
        var baseNeed = life.SkillExpLevel1 + decade * decade * 45 + level * (decade + 8);
        return Math.Min(life.SkillExpLevel99, Math.Max(life.SkillExpLevel1, baseNeed));
    }

    private int GatherExpPerHour(int level) =>
        Interpolate(level, 1, 99, config.LifeSkills.GatherExpLevel1, config.LifeSkills.GatherExpLevel99);

    private int BaseYieldPerHour(int level) =>
        Interpolate(level, 1, 100, config.LifeSkills.BaseYieldLevel1, config.LifeSkills.BaseYieldLevel100);

    private int MaterialYieldPerHour(int level, string grade)
    {
        var life = config.LifeSkills;
        return string.Equals(grade, "high", StringComparison.OrdinalIgnoreCase)
            ? Interpolate(level, 1, 100, life.MaterialYieldHighLevel1, life.MaterialYieldHighLevel100)
            : Interpolate(level, 1, 100, life.MaterialYieldLowLevel1, life.MaterialYieldLowLevel100);
    }

    private static int Interpolate(int level, int minLevel, int maxLevel, int minValue, int maxValue)
    {
        var clamped = Math.Clamp(level, minLevel, maxLevel);
        if (maxLevel <= minLevel) return maxValue;
        var ratio = (clamped - minLevel) / (double)(maxLevel - minLevel);
        return (int)Math.Round(minValue + ratio * (maxValue - minValue));
    }

    private int AlchemyExp(AlchemyDef r) => r.MinLevel switch { >= 100 => 80, >= 71 => 50, >= 51 => 35, >= 31 => 25, >= 11 => 15, _ => config.LifeSkills.AlchemyExpPerCraft };
    private int GetMaxEnergy(PlayerEntity p) => Math.Min(config.LifeSkills.EnergyCap, p.Level > 180 ? config.LifeSkills.EnergyBase + (p.Level - 180) * config.LifeSkills.EnergyPerLevelAfter180 : config.LifeSkills.EnergyBase);
    private bool TrySpendEnergy(PlayerEntity p, int cost) { if (p.Energy < cost) return false; p.Energy -= cost; return true; }
    private static Dictionary<string, int> ParseDaily(string json) => InventoryHelper.Parse(json);
    private static void ClearAfk(PlayerEntity p) { p.AfkType = null; p.AfkMapId = null; p.AfkStartedAt = null; }
    private static string DisplayName(PlayerEntity p) => p.NickName ?? p.Id.ToString();
    private static string FormatDuration(TimeSpan t) => t.TotalHours >= 1 ? $"{(int)t.TotalHours}时{t.Minutes}分" : t.TotalMinutes >= 1 ? $"{t.Minutes}分{t.Seconds}秒" : $"{Math.Max(0, t.Seconds)}秒";
    private string Text(string key, string fallback) =>
        config.TextTemplates.Common.TryGetValue(key, out var text) && !string.IsNullOrWhiteSpace(text) ? text : fallback;

    private string Err(string key, string fallback, params object[] args)
    {
        var template = config.TextTemplates.Errors.TryGetValue(key, out var text) && !string.IsNullOrWhiteSpace(text)
            ? text
            : fallback;
        var body = args.Length == 0 ? template : string.Format(template, args);
        var prefix = string.IsNullOrWhiteSpace(config.TextTemplates.ErrorPrefix) ? "❌" : config.TextTemplates.ErrorPrefix;
        return body.StartsWith(prefix, StringComparison.Ordinal) ? body : $"{prefix}{body}";
    }

    private string ItemName(string key) => GetHerbAreas().SelectMany(x => x.Drops).Concat(GetMineAreas().SelectMany(x => x.Drops)).FirstOrDefault(x => x.Key == key)?.Name
        ?? GetAlchemy().FirstOrDefault(x => x.Output == key)?.Name
        ?? key switch { "lingcao" => "灵草", "xiancao" => "仙草", "xuantie" => "玄铁", "feidan" => "废丹", _ => key };

    private IReadOnlyList<GatherAreaDef> GetHerbAreas() => BuildAreas(config.Herbs, isHerb: true);

    private IReadOnlyList<GatherAreaDef> GetMineAreas() => BuildAreas(config.Mining, isHerb: false);

    private IReadOnlyList<GatherAreaDef> BuildAreas(GatheringAreasFile file, bool isHerb)
    {
        var nextNo = 1;
        var result = new List<GatherAreaDef>();
        foreach (var area in file.Areas.OrderBy(x => x.Id))
        {
            var minSkill = isHerb ? area.MinHerbLevel : area.MinMineLevel;
            var label = !string.IsNullOrWhiteSpace(area.YieldLabel)
                ? area.YieldLabel
                : !string.IsNullOrWhiteSpace(area.IncomeLabel)
                    ? $"{area.IncomeLabel}收益"
                    : isHerb ? "灵草收益" : "玄铁收益";
            var hint = area.AppearHint;
            var drops = new List<GatherDropDef>();
            foreach (var drop in area.Drops)
            {
                var no = drop.No > 0 ? drop.No : nextNo;
                nextNo = Math.Max(nextNo, no + 1);
                var name = drop.DisplayName ?? drop.Label ?? config.GetItemName(drop.Item);
                var group = BuildDropGroup(drop, isHerb);
                var grade = string.IsNullOrWhiteSpace(drop.Grade)
                    ? isHerb && area.Id >= 4 ? "high" : "low"
                    : drop.Grade;
                drops.Add(new GatherDropDef(no, drop.Item, name, group, grade));
            }
            result.Add(new GatherAreaDef(area.Id, area.Name, area.MinLevel, minSkill, label, area.YieldPerHour, hint, area.UseGroupSeparators, drops));
        }
        return result;
    }

    private static string BuildDropGroup(DropEntry drop, bool isHerb)
    {
        if (!string.IsNullOrWhiteSpace(drop.Group)) return drop.Group;
        if (!string.IsNullOrWhiteSpace(drop.EquipLevels))
            return string.Equals(drop.EquipLevels, "法宝", StringComparison.OrdinalIgnoreCase)
                ? "法宝矿石"
                : $"装备矿石（{drop.EquipLevels}）";
        return isHerb ? "" : "装备矿石";
    }

    private IReadOnlyList<AlchemyDef> GetAlchemy() =>
        config.Alchemy.Recipes
            .OrderBy(x => x.Id)
            .Select(x => new AlchemyDef(
                x.Id,
                x.Name,
                x.Output,
                x.MinAlchemyLevel,
                x.Effect,
                x.DailyLimit,
                x.BaseSuccessPercent,
                x.MaxSuccessPercent,
                x.Cost,
                x.EffectText,
                Math.Max(1, x.Count)))
            .ToList();
    private async Task<PlayerEntity?> RequirePlayer(string wxId, CancellationToken ct) =>
        await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);

    private sealed record GatherAreaDef(int Id, string Name, int MinLevel, int MinSkillLevel, string YieldLabel, int YieldPerHour, string Hint, bool UseSeparators, List<GatherDropDef> Drops);
    private sealed record GatherDropDef(int No, string Key, string Name, string Group, string Grade);
    private sealed record AlchemyDef(int Id, string Name, string Output, int MinLevel, string Effect, int DailyLimit, int BasePct, int CapPct, Dictionary<string, int> Cost, string EffectText = "", int Count = 1);
}



