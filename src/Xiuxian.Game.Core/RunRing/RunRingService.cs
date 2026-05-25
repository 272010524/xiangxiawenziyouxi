using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.RunRing;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using RunRingMaterialZone = Xiuxian.Game.Content.Models.RunRingMaterialZone;
using Xiuxian.Game.Core.Economy;
using Xiuxian.Game.Core.Equipment;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.RunRing;

using RunRingState = RunRingStateHelper.RunRingState;

public sealed class RunRingService(XiuxianDbContext db, GameConfigStore config) : IRunRingService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public async Task<string> ShowRunRingAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var state = ParseState(p);
        EnsureWeek(state);
        if (state.RunIndex >= config.RunRing.WeeklyMaxRuns)
            return "本周征伐委托已满（3轮），可【跑环重置】或等待新周自动刷新。";
        EnsureTask(state, p.Level, p.MaxMapUnlocked);
        var decay = GetDecay(state.RunIndex);
        var (cult, stone) = GetRingReward(state.CurrentRing, decay);
        var zone = GetMaterialZone(p.Level);
        var runLabel = state.RunIndex switch { 0 => "第一轮", 1 => "第二轮", 2 => "第三轮", _ => $"第{state.RunIndex + 1}轮" };
        return $"""
            =====🧙征伐委托·跑环🧙=====
            📦物资分区：{zone.Name}（Lv.{zone.MinLevel}-{zone.MaxLevel}）
            🔁本周轮次：{Math.Min(state.RunIndex + 1, config.RunRing.WeeklyMaxRuns)}/{config.RunRing.WeeklyMaxRuns}（{runLabel}）
            🛞当前：第{state.CurrentRing}/{config.RunRing.RingsPerRun}环
            🎡本轮收益：{(int)(decay * 100)}%（2/3轮50%/20%）
            ⏩跳过剩余：{state.SkipsRemaining}（用尽后需{config.RunRing.PaidSkipTianJing}仙玉）
            🧚‍♂委托人：{state.ClientName}
            📋内容：{state.CurrentTaskDesc}
            🛅提交：{state.SubmitHint}
            本环预览：修为+{cult} 灵石+{stone}
            ===============
            【提交跑环】【跳过跑环】【跑环重置】
            """;
    }

    public async Task<(bool Ok, string Reply)> SubmitRunRingAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var state = ParseState(p);
        EnsureWeek(state);
        if (state.RunIndex >= config.RunRing.WeeklyMaxRuns)
            return (false, "本周征伐委托次数已用完。");
        var flags = Players.PlayerFlagsHelper.Load(p);
        var mercSkip = flags.ActiveMercenary == "runring_skip";
        if (!CheckTask(p, state))
        {
            if (!mercSkip)
                return (false, $"未满足：{state.SubmitHint}");
        }
        else
            ApplyTaskCost(p, state);

        if (mercSkip)
        {
            flags.ActiveMercenary = null;
            Players.PlayerFlagsHelper.Save(p, flags);
        }
        var decay = GetDecay(state.RunIndex);
        var (cult, stone) = GetRingReward(state.CurrentRing, decay);
        p.Cultivation += cult;
        p.SpiritStones += CurrencyBoostHelper.ApplySpiritStoneBonus(p, config, stone);

        var milestone = config.RunRing.Milestones.FirstOrDefault(m => m.Ring == state.CurrentRing);
        string? bonus = null;
        if (milestone is not null)
        {
            var inv = InventoryHelper.Parse(p.InventoryJson);
            InventoryHelper.Add(inv, milestone.Item, milestone.Count);
            InventoryHelper.Save(p, inv);
            bonus = $"🎁{config.GetItemName(milestone.Item)}×{milestone.Count}";
        }

        state.CurrentRing++;
        var finishedRun = state.CurrentRing > config.RunRing.RingsPerRun;
        if (finishedRun)
        {
            state.RunIndex++;
            state.CurrentRing = 1;
            state.SkipsRemaining = config.RunRing.FreeSkipsPerRun;
            ClearTask(state);
        }
        else
        {
            ClearTask(state);
            EnsureTask(state, p.Level, p.MaxMapUnlocked);
        }

        SaveState(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        var tail = finishedRun
            ? state.RunIndex >= config.RunRing.WeeklyMaxRuns
                ? "\n🎉本周三轮征伐委托全部完成！"
                : $"\n🎊本轮百环完成！可开始第{state.RunIndex + 1}轮（收益衰减）。"
            : $"\n🔁当前第{state.CurrentRing}环\n🧚‍♂委托人：{state.ClientName}\n📋{state.CurrentTaskDesc}";
        return (true, $"🥰完成第{(finishedRun ? config.RunRing.RingsPerRun : state.CurrentRing - 1)}环！修为+{cult} 灵石+{stone}" + (bonus is null ? "" : $"\n{bonus}") + tail);
    }

    public async Task<(bool Ok, string Reply)> SkipRunRingAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var state = ParseState(p);
        EnsureWeek(state);
        if (state.RunIndex >= config.RunRing.WeeklyMaxRuns)
            return (false, "本周征伐委托次数已用完。");

        if (state.SkipsRemaining > 0)
            state.SkipsRemaining--;
        else
        {
            if (p.TianJing < config.RunRing.PaidSkipTianJing)
                return (false, $"免费跳过已用尽，需要仙玉×{config.RunRing.PaidSkipTianJing}");
            p.TianJing -= config.RunRing.PaidSkipTianJing;
        }

        var decay = GetDecay(state.RunIndex);
        var (cult, stone) = GetRingReward(state.CurrentRing, decay);
        p.Cultivation += cult;
        p.SpiritStones += CurrencyBoostHelper.ApplySpiritStoneBonus(p, config, stone);
        if (state.TaskType == "map_taofa")
            state.TaofaDone = true;
        state.CurrentRing++;
        if (state.CurrentRing > config.RunRing.RingsPerRun)
        {
            state.RunIndex++;
            state.CurrentRing = 1;
            state.SkipsRemaining = config.RunRing.FreeSkipsPerRun;
        }
        ClearTask(state);
        EnsureTask(state, p.Level, p.MaxMapUnlocked);
        SaveState(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"⏩跳过本环，修为+{cult} 灵石+{stone}\n🧚‍♂{state.ClientName}：{state.CurrentTaskDesc}");
    }

    public async Task<(bool Ok, string Reply)> SubmitEquipmentForRunRingAsync(string wxId, int bagId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var state = ParseState(p);
        if (state.TaskType != RunRingTaskTypes.SubmitEquipment)
            return (false, "当前跑环任务不需要提交装备");
        if (state.EquipSubmitted)
            return (false, "本环装备已提交，请【提交跑环】");

        var data = EquipmentStateHelper.Load(p);
        var entry = data.Bag.FirstOrDefault(e => e.Id == bagId);
        if (entry is null) return (false, $"背包无编号 {bagId} 的装备");
        if (entry.Locked) return (false, "锁定装备不可上交征伐");
        if (!MeetsGrade(entry.Grade, state.MinEquipGrade))
            return (false, $"需要评级≥{state.MinEquipGrade}，当前【{entry.Name}】为{entry.Grade}");

        data.Bag.Remove(entry);
        foreach (var kv in data.Equipped.Where(kv => kv.Value == bagId).ToList())
            data.Equipped.Remove(kv.Key);
        EquipmentStateHelper.Save(p, data);
        state.EquipSubmitted = true;
        SaveState(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"📦已上交【{entry.Name}】（{entry.Grade}），满足委托人要求，可【提交跑环】");
    }

    public async Task<(bool Ok, string Reply)> ResetRunRingAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        p.RunRingJson = "";
        await db.SaveChangesAsync(cancellationToken);
        return (true, "征伐跑环已重置（环数/轮次/本周进度），可重新开始。");
    }

    public async Task RecordLilianMinutesAsync(string wxId, int minutes, CancellationToken cancellationToken = default)
    {
        if (minutes <= 0) return;
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return;
        var state = ParseState(p);
        if (state.TaskType != "afk_lilian") return;
        state.LilianProgress += minutes;
        SaveState(p, state);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RecordExploreAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return;
        var state = ParseState(p);
        if (state.TaskType != "explore_once") return;
        state.ExploreDone = true;
        SaveState(p, state);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task RecordAlchemyAsync(string wxId, CancellationToken cancellationToken = default) =>
        BumpCounter(wxId, "alchemy_once", s => s.AlchemyDone++, cancellationToken);

    public Task RecordForgeAsync(string wxId, CancellationToken cancellationToken = default) =>
        BumpCounter(wxId, "forge_once", s => s.ForgeDone++, cancellationToken);

    public Task RecordDungeonClearAsync(string wxId, CancellationToken cancellationToken = default) =>
        BumpCounter(wxId, "dungeon_once", s => s.DungeonDone++, cancellationToken);

    public Task RecordRefineAsync(string wxId, CancellationToken cancellationToken = default) =>
        BumpCounter(wxId, "refine_once", s => s.RefineDone++, cancellationToken);

    private async Task BumpCounter(string wxId, string taskType, Action<RunRingState> bump, CancellationToken ct)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return;
        var state = ParseState(p);
        if (state.TaskType != taskType) return;
        bump(state);
        SaveState(p, state);
        await db.SaveChangesAsync(ct);
    }

    private void ApplyTaskCost(Infrastructure.Data.Entities.PlayerEntity p, RunRingState state)
    {
        if (state.TaskType == "submit_item" && state.ItemKey is not null)
        {
            var inv = InventoryHelper.Parse(p.InventoryJson);
            InventoryHelper.Add(inv, state.ItemKey, -state.NeedCount);
            InventoryHelper.Save(p, inv);
        }
        else if (state.TaskType == "submit_spirit_stones")
        {
            p.SpiritStones -= state.NeedCount;
        }
    }

    private bool CheckTask(Infrastructure.Data.Entities.PlayerEntity p, RunRingState state) => state.TaskType switch
    {
        "submit_item" => InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), state.ItemKey!) >= state.NeedCount,
        "submit_spirit_stones" => p.SpiritStones >= state.NeedCount,
        "afk_lilian" => state.LilianProgress >= state.NeedMinutes,
        "explore_once" => state.ExploreDone,
        "alchemy_once" => state.AlchemyDone >= state.NeedCount,
        "forge_once" => state.ForgeDone >= state.NeedCount,
        "dungeon_once" => state.DungeonDone >= state.NeedCount,
        "map_taofa" => state.TaofaDone,
        "refine_once" => state.RefineDone >= state.NeedCount,
        "life_skill_level" => CheckLifeSkillLevel(p, state),
        RunRingTaskTypes.SubmitEquipment => state.EquipSubmitted,
        "free" => true,
        _ => true
    };

    private RunRingMaterialZone GetMaterialZone(int playerLevel)
    {
        var zones = config.RunRing.MaterialZones;
        if (zones.Count == 0)
            return new RunRingMaterialZone { MinLevel = 1, MaxLevel = 9999, Name = "征伐物资" };
        return zones.LastOrDefault(z => playerLevel >= z.MinLevel) ?? zones[0];
    }

    private void EnsureTask(RunRingState state, int playerLevel, int maxMapUnlocked)
    {
        if (!string.IsNullOrEmpty(state.CurrentTaskDesc)) return;
        var zone = GetMaterialZone(playerLevel);
        var pool = config.RunRing.TaskPool
            .Where(t => t.MinLevel <= playerLevel && (t.MaxLevel <= 0 || t.MaxLevel >= playerLevel))
            .Where(t => t.MinLevel >= zone.MinLevel && t.MinLevel <= zone.MaxLevel)
            .ToList();
        if (pool.Count == 0)
            pool = config.RunRing.TaskPool.Where(t => t.MinLevel <= playerLevel).ToList();
        if (pool.Count == 0) pool = config.RunRing.TaskPool;
        if (pool.Count == 0) return;
        var t = RunRingTaskPicker.Pick(pool, playerLevel, config.RunRing);
        state.TaskType = t.Type;
        state.ItemKey = t.Item;
        state.NeedCount = t.Count > 0 ? t.Count : 1;
        state.NeedMinutes = t.Minutes > 0 ? t.Minutes : t.Count;
        state.ClientName = string.IsNullOrWhiteSpace(t.Client) ? ZhengfaRunRingTexts.PickClient() : t.Client;
        state.ExploreDone = false;
        state.LilianProgress = 0;
        state.AlchemyDone = 0;
        state.ForgeDone = 0;
        state.DungeonDone = 0;
        state.TaofaDone = false;
        state.TaofaMapId = 0;
        state.RefineDone = 0;
        state.EquipSubmitted = false;
        state.MinEquipGrade = string.IsNullOrWhiteSpace(t.Item) ? "C" : t.Item.Trim().ToUpperInvariant();
        state.LifeSkillKey = t.Skill ?? "";
        state.LifeSkillTargetLevel = t.TargetLevel > 0 ? t.TargetLevel : t.Count;

        if (t.Type == "map_taofa")
        {
            state.TaofaMapId = PickTaofaMap(playerLevel, maxMapUnlocked);
            var map = config.Maps.Maps.FirstOrDefault(m => m.Id == state.TaofaMapId);
            var mapName = map?.Name ?? $"地图{state.TaofaMapId}";
            var storyTpl = string.IsNullOrWhiteSpace(t.Story)
                ? "征伐令显示【{map}】一带有倭寇/异兽流窜，请前往讨伐。"
                : t.Story;
            state.CurrentTaskDesc = storyTpl.Replace("{map}", mapName);
            state.SubmitHint = $"移动地图#{state.TaofaMapId}【{mapName}】进行【跑环讨伐】";
        }
        else
        {
            state.CurrentTaskDesc = string.IsNullOrWhiteSpace(t.Story) ? t.Desc : t.Story;
            var rawHint = t.Type switch
            {
                "submit_item" => $"需要 {config.GetItemName(t.Item!)}×{state.NeedCount}，集齐后【提交跑环】",
                "submit_spirit_stones" => $"捐献灵石×{state.NeedCount}",
                "afk_lilian" => $"累计历练 {state.NeedMinutes} 分钟（{state.LilianProgress}/{state.NeedMinutes}）",
                "explore_once" => "完成一次【秘境#地图编号】",
                "alchemy_once" => "【炼丹#编号】1次",
                "forge_once" => "【锻造#境界#剑】或锻造背包流程 1次",
                "dungeon_once" => "通关副本后【领取副本】",
                "free" => "拜访委托人听取嘱托",
                "refine_once" => "【洗练】或装备精炼流程 1 次",
                "life_skill_level" => $"{SkillName(state.LifeSkillKey)}等级≥{state.LifeSkillTargetLevel}",
                RunRingTaskTypes.SubmitEquipment => $"【提交装备#背包编号】上交评级≥{state.MinEquipGrade}的征伐装备",
                _ => t.Desc
            };
            state.SubmitHint = ZhengfaRunRingTexts.FormatSubmitHint(t.Type, rawHint);
        }
        if (state.CurrentRing == 1 && state.SkipsRemaining <= 0)
            state.SkipsRemaining = config.RunRing.FreeSkipsPerRun;
    }

    private static bool CheckLifeSkillLevel(Infrastructure.Data.Entities.PlayerEntity p, RunRingState state) =>
        state.LifeSkillKey switch
        {
            "forge" => p.ForgeLevel >= state.LifeSkillTargetLevel,
            "alchemy" => p.AlchemyLevel >= state.LifeSkillTargetLevel,
            "mine" => p.MineLevel >= state.LifeSkillTargetLevel,
            "herb" => p.HerbLevel >= state.LifeSkillTargetLevel,
            _ => false
        };

    private static string SkillName(string key) => key switch
    {
        "forge" => "锻造",
        "alchemy" => "炼丹",
        "mine" => "采矿",
        "herb" => "采药",
        _ => key
    };

    private static void ClearTask(RunRingState state)
    {
        state.TaskType = "";
        state.ItemKey = null;
        state.CurrentTaskDesc = "";
        state.SubmitHint = "";
        state.ClientName = "";
        state.TaofaMapId = 0;
        state.TaofaDone = false;
        state.EquipSubmitted = false;
        state.MinEquipGrade = "C";
    }

    private static int GradeRank(string grade) => grade.ToUpperInvariant() switch
    {
        "C" => 1,
        "B" => 2,
        "A" => 3,
        "S" => 4,
        "神" => 5,
        _ => grade.Contains('神', StringComparison.Ordinal) ? 5 : 1
    };

    private static bool MeetsGrade(string actual, string required) =>
        GradeRank(actual) >= GradeRank(required);

    private int PickTaofaMap(int playerLevel, int maxMapUnlocked)
    {
        var maxId = Math.Max(1, maxMapUnlocked);
        var candidates = config.Maps.Maps
            .Where(m => m.Id <= maxId && m.Id >= 1 && m.UnlockLevel <= playerLevel + 10)
            .ToList();
        if (candidates.Count == 0)
            candidates = config.Maps.Maps.Where(m => m.Id <= maxId).ToList();
        if (candidates.Count == 0)
            return 1;
        var easy = candidates.Where(m => m.UnlockLevel <= Math.Max(1, playerLevel - 5)).ToList();
        var pool = easy.Count > 0 ? easy : candidates;
        return pool[Random.Shared.Next(pool.Count)].Id;
    }

    private double GetDecay(int runIndex) =>
        runIndex < config.RunRing.RewardDecay.Count ? config.RunRing.RewardDecay[runIndex] : 0.2;

    private (long Cult, long Stone) GetRingReward(int ring, double decay)
    {
        var samples = config.RunRing.RingRewardSamples.OrderBy(s => s.Ring).ToList();
        if (samples.Count == 0)
            return ((long)(2000 * ring * decay), (long)(1000 * ring * decay));

        if (ring <= samples[0].Ring)
            return Scale(samples[0], decay);
        if (ring >= samples[^1].Ring)
            return Scale(samples[^1], decay);

        for (var i = 0; i < samples.Count - 1; i++)
        {
            var a = samples[i];
            var b = samples[i + 1];
            if (ring >= a.Ring && ring <= b.Ring)
            {
                var t = (ring - a.Ring) / (double)(b.Ring - a.Ring);
                var cult = (long)((a.Cultivation + (b.Cultivation - a.Cultivation) * t) * decay);
                var stone = (long)((a.SpiritStones + (b.SpiritStones - a.SpiritStones) * t) * decay);
                return (cult, stone);
            }
        }
        return Scale(samples[^1], decay);
    }

    private static (long, long) Scale(RunRingRewardSample s, double decay) =>
        ((long)(s.Cultivation * decay), (long)(s.SpiritStones * decay));

    private static void EnsureWeek(RunRingState state)
    {
        var wk = GetWeekKey();
        if (state.WeekKey == wk) return;
        state.WeekKey = wk;
        state.RunIndex = 0;
        state.CurrentRing = 1;
        state.SkipsRemaining = 1;
        ClearTask(state);
    }

    private static string GetWeekKey()
    {
        var cn = DateTime.UtcNow.AddHours(8);
        return $"{cn.Year}-W{System.Globalization.ISOWeek.GetWeekOfYear(cn):D2}";
    }

    private static RunRingState ParseState(Infrastructure.Data.Entities.PlayerEntity p) =>
        RunRingStateHelper.Load(p);

    private static void SaveState(Infrastructure.Data.Entities.PlayerEntity p, RunRingState s) =>
        RunRingStateHelper.Save(p, s);
}
