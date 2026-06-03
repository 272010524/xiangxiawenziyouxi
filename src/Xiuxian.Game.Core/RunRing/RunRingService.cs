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
    private const string LevelGateMessage = "❌元婴境后凝结神识，91级方可接取跑环。";
    private const string UnderLevelContinueHint = "达到91级后可继续提交跑环。";

    public async Task<string> ShowRunRingAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        if (!MeetsRunRingLevel(p.Level))
            return LevelGateMessage;
        var state = ParseState(p);
        EnsureWeek(state);
        if (state.RunIndex >= config.RunRing.WeeklyMaxRuns)
            return "本周跑环已满（3轮），可使用【跑环重置】（每周1次）或等待下周一刷新。";
        EnsureTask(state, p);
        var decay = GetDecay(state.RunIndex);
        var (cult, stone) = GetRingReward(state.CurrentRing, decay, p.Level);
        var runLabel = state.RunIndex switch { 0 => "第一轮", 1 => "第二轮", 2 => "第三轮", _ => $"第{state.RunIndex + 1}轮" };
        var resetAvail = state.WeeklyResetUsed ? 0 : config.RunRing.WeeklyResetChances;
        var resetMax = config.RunRing.WeeklyResetChances;
        return $"""
            =====🧙跑环🧙=====
            🎚当前等级：{p.Level}
            🔁本周完成轮数：{Math.Min(state.RunIndex, config.RunRing.WeeklyMaxRuns)}/{config.RunRing.WeeklyMaxRuns}
            🌀当前：{runLabel} · 第{state.CurrentRing}/{config.RunRing.RingsPerRun}环
            🔄本周重置机会：{resetAvail}/{resetMax}（每周一0点补充，不累计）
            🎡本轮收益：{(int)(decay * 100)}%（第一轮100% · 第二轮50% · 第三轮20%）
            ⏩跳过剩余：{state.SkipsRemaining}（用尽后需{config.RunRing.PaidSkipTianJing}仙玉）
            🎁50环获得乾坤宝盒，100环获得鸿蒙宝盒。
            📦宝盒开箱与鸿蒙仙气：【跑环宝盒】
            📌门槛：91级（元婴神识）方可接取跑环。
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
        if (!MeetsRunRingLevel(p.Level))
            return (false, HasRunRingProgress(ParseState(p)) ? UnderLevelContinueHint : LevelGateMessage);
        var state = ParseState(p);
        EnsureWeek(state);
        if (state.RunIndex >= config.RunRing.WeeklyMaxRuns)
            return (false, "本周跑环次数已用完（最多3轮）。");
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
        var (cult, stone) = GetRingReward(state.CurrentRing, decay, p.Level);
        p.Cultivation += cult;
        p.SpiritStones += CurrencyBoostHelper.ApplySpiritStoneBonus(p, config, stone);

        string? bonus = null;
        if (TryGrantMilestone(p, state, state.CurrentRing, out var milestoneBonus))
            bonus = milestoneBonus;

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
            EnsureTask(state, p);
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
        if (!MeetsRunRingLevel(p.Level))
            return (false, LevelGateMessage);
        var state = ParseState(p);
        EnsureWeek(state);
        if (state.RunIndex >= config.RunRing.WeeklyMaxRuns)
            return (false, "本周跑环次数已用完（最多3轮）。");

        if (state.SkipsRemaining > 0)
            state.SkipsRemaining--;
        else
        {
            if (p.TianJing < config.RunRing.PaidSkipTianJing)
                return (false, $"免费跳过已用尽，需要仙玉×{config.RunRing.PaidSkipTianJing}");
            p.TianJing -= config.RunRing.PaidSkipTianJing;
        }

        var decay = GetDecay(state.RunIndex);
        var (cult, stone) = GetRingReward(state.CurrentRing, decay, p.Level);
        p.Cultivation += cult;
        p.SpiritStones += CurrencyBoostHelper.ApplySpiritStoneBonus(p, config, stone);
        TryGrantMilestone(p, state, state.CurrentRing, out _);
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
        EnsureTask(state, p);
        SaveState(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"⏩跳过本环，修为+{cult} 灵石+{stone}\n🧚‍♂{state.ClientName}：{state.CurrentTaskDesc}");
    }

    public async Task<(bool Ok, string Reply)> SubmitEquipmentForRunRingAsync(string wxId, int bagId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (!MeetsRunRingLevel(p.Level))
            return (false, LevelGateMessage);
        var state = ParseState(p);
        if (state.TaskType is not (RunRingTaskTypes.SubmitEquipment or RunRingTaskTypes.SubmitEquipmentByRealm))
            return (false, "当前跑环任务不需要提交装备");
        if (state.EquipSubmitted)
            return (false, "本环装备已提交，请【提交跑环】");

        var data = EquipmentStateHelper.Load(p);
        var entry = data.Bag.FirstOrDefault(e => e.Id == bagId);
        if (entry is null) return (false, $"背包无编号 {bagId} 的装备");
        if (data.Equipped.Values.Contains(bagId))
            return (false, "已穿戴装备不可提交跑环，请先卸下");
        if (entry.Locked) return (false, "锁定装备不可上交征伐");
        if (state.TaskType == RunRingTaskTypes.SubmitEquipmentByRealm)
        {
            if (!string.Equals(entry.Slot, state.RequiredEquipSlot, StringComparison.OrdinalIgnoreCase))
                return (false, $"需要{EquipmentStateHelper.SlotCn.GetValueOrDefault(state.RequiredEquipSlot, state.RequiredEquipSlot)}，当前为{EquipmentStateHelper.SlotCn.GetValueOrDefault(entry.Slot, entry.Slot)}");
            if (!string.IsNullOrWhiteSpace(entry.RealmBand) &&
                !string.Equals(entry.RealmBand, state.RequiredEquipRealmKey, StringComparison.OrdinalIgnoreCase))
            {
                var band = config.EquipmentRealms.RealmBands.FirstOrDefault(b => b.Key == state.RequiredEquipRealmKey);
                return (false, $"需要【{band?.DisplayName ?? state.RequiredEquipRealmKey}】境界装备");
            }
        }
        else if (!MeetsGrade(entry.Grade, state.MinEquipGrade))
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
        if (!MeetsRunRingLevel(p.Level))
            return (false, LevelGateMessage);
        var state = ParseState(p);
        EnsureWeek(state);
        if (state.WeeklyResetUsed)
            return (false, "本周跑环重置机会已使用（每周一0点补充1次，不累计）。");
        if (!HasRunRingProgress(state))
            return (false, "当前没有进行中的跑环，无需重置。");
        if (state.RunIndex >= config.RunRing.WeeklyMaxRuns)
            return (false, "本周3轮跑环已全部完成，无法重置进行中进度。");

        state.WeeklyResetUsed = true;
        state.CurrentRing = 1;
        state.SkipsRemaining = config.RunRing.FreeSkipsPerRun;
        state.MilestoneClaims.RemoveAll(c => c.RunIndex == state.RunIndex);
        ClearTask(state);
        EnsureTask(state, p);
        SaveState(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true,
            $"🔄已重置当前跑环：回到第{state.RunIndex + 1}轮第1环，50/100环宝盒可再次领取。\n本周重置机会已用尽（0/{config.RunRing.WeeklyResetChances}）。");
    }

    public async Task<(bool Ok, string Reply)> AdminClearRunRingAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        p.RunRingJson = "";
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, "跑环状态已清空（GM），可重新【跑环】。");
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
        if (state.TaskType != RunRingTaskTypes.ExploreOnce) return;
        var today = RunRingExploreBaseline.ReadExploresToday(p);
        if (today > state.ExploreBaselineExploresToday)
            state.ExploreDone = true;
        SaveState(p, state);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<(bool Ok, string Reply)> RecordDisturbAsync(string wxId, string? targetWxId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (!MeetsRunRingLevel(p.Level))
            return (false, LevelGateMessage);
        var state = ParseState(p);
        if (state.TaskType != RunRingTaskTypes.DisturbOnce)
            return (false, "当前跑环任务不需要干扰");
        if (state.DisturbDone)
            return (true, "本环干扰已完成，请【提交跑环】");
        var cdMin = config.RunRingTaskQuotas.InterfereTask.CooldownMinutes;
        if (cdMin > 0 && state.LastDisturbAtUnix > 0)
        {
            var elapsed = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - state.LastDisturbAtUnix;
            if (elapsed < cdMin * 60L)
                return (false, $"干扰行为冷却中（{cdMin}分钟，本阶段仅用于跑环任务完成，不施加负面效果）");
        }
        state.DisturbDone = true;
        state.LastDisturbAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        SaveState(p, state);
        await db.SaveChangesAsync(ct);
        var targetNote = string.IsNullOrWhiteSpace(targetWxId) ? "任意仙友" : targetWxId;
        return (true,
            $"已对【{targetNote}】记录干扰行为（跑环任务已达成；本阶段无负面效果），可【提交跑环】");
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
        if (state.TaskType == RunRingTaskTypes.SubmitBoundTianjing)
            p.BoundTianJing -= state.NeedCount;
        else if (state.TaskType == RunRingTaskTypes.SubmitSpeedToken)
        {
            var inv = InventoryHelper.Parse(p.InventoryJson);
            InventoryHelper.Add(inv, "speed_token", -state.NeedCount);
            InventoryHelper.Save(p, inv);
        }
        else if (state.TaskType == RunRingTaskTypes.SubmitItem && state.ItemKey is not null)
        {
            var inv = InventoryHelper.Parse(p.InventoryJson);
            InventoryHelper.Add(inv, state.ItemKey, -state.NeedCount);
            InventoryHelper.Save(p, inv);
        }
        else if (state.TaskType == "submit_spirit_stones")
            p.SpiritStones -= state.NeedCount;
    }

    private bool CheckTask(Infrastructure.Data.Entities.PlayerEntity p, RunRingState state) => state.TaskType switch
    {
        "submit_item" => state.ItemKey == "bound_tianjing_pack"
            ? p.BoundTianJing >= state.NeedCount
            : InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), state.ItemKey!) >= state.NeedCount,
        RunRingTaskTypes.SubmitBoundTianjing => p.BoundTianJing >= state.NeedCount,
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
        RunRingTaskTypes.SubmitEquipmentByRealm => state.EquipSubmitted,
        RunRingTaskTypes.SubmitSpeedToken => InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "speed_token") >= state.NeedCount,
        RunRingTaskTypes.DisturbOnce => state.DisturbDone,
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

    private void EnsureRingPlan(RunRingState state, int playerLevel)
    {
        if (!config.IsRunRingTaskQuotasActive) return;
        if (state.RingPlan.Count == config.RunRing.RingsPerRun && state.PlanRunIndex == state.RunIndex)
            return;
        var plan = RunRingTaskQuotaService.BuildPlan(playerLevel, state.RunIndex, config.RunRingTaskQuotas);
        state.RingPlan = plan.Categories;
        state.PlanRunIndex = state.RunIndex;
        state.ForcedLowerRealmRing = plan.ForcedLowerRealmRingIndex;
    }

    private void EnsureTask(RunRingState state, Infrastructure.Data.Entities.PlayerEntity p)
    {
        if (!string.IsNullOrEmpty(state.CurrentTaskDesc)) return;
        var playerLevel = p.Level;
        var maxMapUnlocked = p.MaxMapUnlocked;
        EnsureRingPlan(state, playerLevel);
        var zone = GetMaterialZone(playerLevel);
        var pool = config.RunRing.TaskPool
            .Where(t => t.MinLevel <= playerLevel && (t.MaxLevel <= 0 || t.MaxLevel >= playerLevel))
            .Where(t => t.MinLevel >= zone.MinLevel && t.MinLevel <= zone.MaxLevel)
            .ToList();
        if (pool.Count == 0)
            pool = config.RunRing.TaskPool.Where(t => t.MinLevel <= playerLevel).ToList();
        if (pool.Count == 0) pool = config.RunRing.TaskPool;
        if (pool.Count == 0) return;

        string? plannedCategory = null;
        if (config.IsRunRingTaskQuotasActive &&
            state.RingPlan.Count >= state.CurrentRing &&
            state.CurrentRing >= 1)
            plannedCategory = state.RingPlan[state.CurrentRing - 1];

        if (!string.IsNullOrWhiteSpace(plannedCategory) &&
            !string.Equals(plannedCategory, "filler", StringComparison.OrdinalIgnoreCase))
        {
            var catPool = pool.Where(t =>
                RunRingTaskCategories.MatchesCategory(plannedCategory, t.Type, t.Item, t.Skill)).ToList();
            if (catPool.Count > 0) pool = catPool;
        }

        var t = RunRingTaskPicker.Pick(pool, playerLevel, config.RunRing);
        state.TaskType = t.Type;
        state.ItemKey = t.Item;
        state.NeedCount = t.Count > 0 ? t.Count : 1;
        if (t.Type is RunRingTaskTypes.SubmitItem or RunRingTaskTypes.SubmitSpiritStones)
            state.NeedCount = ScaleMaterialCount(state.NeedCount, state.RunIndex);
        if (plannedCategory == RunRingTaskCategories.BoundTianjing ||
            t.Type == RunRingTaskTypes.SubmitBoundTianjing ||
            (t.Type == RunRingTaskTypes.SubmitItem && t.Item == "bound_tianjing_pack"))
        {
            state.TaskType = RunRingTaskTypes.SubmitBoundTianjing;
            state.ItemKey = null;
            state.NeedCount = PickBoundTianjingSubmitCount(playerLevel, state.RunIndex);
        }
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
        state.DisturbDone = false;
        if (t.Type == RunRingTaskTypes.ExploreOnce)
            state.ExploreBaselineExploresToday = RunRingExploreBaseline.ReadExploresToday(p);
        state.MinEquipGrade = string.IsNullOrWhiteSpace(t.Item) ? "C" : t.Item.Trim().ToUpperInvariant();
        state.LifeSkillKey = t.Skill ?? "";
        state.LifeSkillTargetLevel = t.TargetLevel > 0 ? t.TargetLevel : t.Count;

        if (t.Type == RunRingTaskTypes.SubmitEquipmentByRealm ||
            (plannedCategory == RunRingTaskCategories.SubmitEquipmentByRealm &&
             t.Type == RunRingTaskTypes.SubmitEquipment))
        {
            state.TaskType = RunRingTaskTypes.SubmitEquipmentByRealm;
            var forceLower = state.ForcedLowerRealmRing == state.CurrentRing - 1;
            var below = config.RunRingTaskQuotas.EquipmentTaskRules.ForcedLowerRealmLevelsBelow;
            (state.RequiredEquipRealmKey, state.RequiredEquipSlot) =
                RunRingRealmBandHelper.PickEquipmentRequirement(config, playerLevel, forceLower, below);
        }
        else if (t.Type == RunRingTaskTypes.SubmitSpeedToken)
            state.ItemKey = "speed_token";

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
                RunRingTaskTypes.SubmitEquipmentByRealm =>
                    $"【提交装备#背包编号】上交{EquipmentStateHelper.SlotCn.GetValueOrDefault(state.RequiredEquipSlot, state.RequiredEquipSlot)}（{RealmDisplayName(state.RequiredEquipRealmKey)}境界）",
                RunRingTaskTypes.SubmitSpeedToken => $"提交速通令×{state.NeedCount}",
                RunRingTaskTypes.SubmitBoundTianjing => $"提交绑定天晶×{state.NeedCount}（不足不扣）",
                RunRingTaskTypes.DisturbOnce =>
                    "对任意玩家【干扰@玩家】【干扰#玩家】一次（本阶段仅跑环完成，无负面效果）",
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
        state.RequiredEquipRealmKey = "";
        state.RequiredEquipSlot = "";
        state.DisturbDone = false;
    }

    private int ScaleMaterialCount(int count, int runIndex) =>
        config.IsRunRingTaskQuotasActive && config.RunRingTaskQuotas.RoundDifficulty.Count > 0
            ? RunRingTaskQuotaService.ScaleMaterialCount(count, runIndex, config.RunRingTaskQuotas)
            : runIndex <= 0
                ? count
                : runIndex == 1
                    ? Math.Max(1, (int)Math.Round(count * (0.7 + Random.Shared.NextDouble() * 0.3)))
                    : count;

    private int PickBoundTianjingSubmitCount(int playerLevel, int runIndex)
    {
        var tier = config.RunRingTaskQuotas.FlowersAndBoundTianjingByPlayerLevel
            .FirstOrDefault(t => playerLevel >= t.MinLevel && playerLevel <= t.MaxLevel)
            ?? config.RunRingTaskQuotas.FlowersAndBoundTianjingByPlayerLevel.LastOrDefault();
        if (tier is null) return 1;
        var mode = RunRingTaskQuotaService.GetRoundDifficulty(config.RunRingTaskQuotas, runIndex)?.MaterialMode ?? "random";
        var raw = mode == "max"
            ? tier.TotalOccurrencesMax
            : Random.Shared.Next(tier.TotalOccurrencesMin, tier.TotalOccurrencesMax + 1);
        return Math.Max(1, RunRingTaskQuotaService.ScaleMaterialCount(raw, runIndex, config.RunRingTaskQuotas));
    }

    private string RealmDisplayName(string realmKey) =>
        config.EquipmentRealms.RealmBands.FirstOrDefault(b => b.Key == realmKey)?.DisplayName ?? realmKey;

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

    private (long Cult, long Stone) GetRingReward(int ring, double decay, int playerLevel) =>
        RunRingPhase28ARewardCalculator.ForRing(ring, playerLevel, decay, config, config.RunRing);

    private bool MeetsRunRingLevel(int level) => level >= config.RunRing.MinPlayerLevel;

    private static bool HasRunRingProgress(RunRingState state) =>
        state.RunIndex > 0 ||
        state.CurrentRing > 1 ||
        !string.IsNullOrWhiteSpace(state.TaskType) ||
        state.MilestoneClaims.Count > 0;

    private bool TryGrantMilestone(Infrastructure.Data.Entities.PlayerEntity p, RunRingState state, int ring, out string? bonus)
    {
        bonus = null;
        var milestone = config.RunRing.Milestones.FirstOrDefault(m => m.Ring == ring);
        if (milestone is null) return false;
        if (state.MilestoneClaims.Any(c => c.RunIndex == state.RunIndex && c.Ring == ring))
            return false;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        InventoryHelper.Add(inv, milestone.Item, milestone.Count);
        InventoryHelper.Save(p, inv);
        state.MilestoneClaims.Add(new RunRingStateHelper.RunRingMilestoneClaim { RunIndex = state.RunIndex, Ring = ring });
        bonus = $"🎁{config.GetItemName(milestone.Item)}×{milestone.Count}";
        return true;
    }

    private static void EnsureWeek(RunRingState state)
    {
        var wk = GetWeekKey();
        if (state.WeekKey == wk) return;
        state.WeekKey = wk;
        state.RunIndex = 0;
        state.CurrentRing = 1;
        state.SkipsRemaining = 1;
        state.WeeklyResetUsed = false;
        state.MilestoneClaims.Clear();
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
