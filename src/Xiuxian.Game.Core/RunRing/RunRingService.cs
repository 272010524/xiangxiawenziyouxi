using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.RunRing;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.RunRing;

public sealed class RunRingService(XiuxianDbContext db, GameConfigStore config) : IRunRingService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public async Task<string> ShowRunRingAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var state = ParseState(p);
        EnsureWeek(state);
        if (state.RunIndex >= config.RunRing.WeeklyMaxRuns)
            return "本周跑环次数已满（3轮），可【跑环重置】或等待新周自动刷新。";
        EnsureTask(state);
        var decay = GetDecay(state.RunIndex);
        var (cult, stone) = GetRingReward(state.CurrentRing, decay);
        var runLabel = state.RunIndex switch { 0 => "第一轮", 1 => "第二轮", 2 => "第三轮", _ => $"第{state.RunIndex + 1}轮" };
        return $"""
            =====🧙跑环🧙=====
            🔁本周轮次：{Math.Min(state.RunIndex + 1, config.RunRing.WeeklyMaxRuns)}/{config.RunRing.WeeklyMaxRuns}（{runLabel}）
            🛞当前：第{state.CurrentRing}/{config.RunRing.RingsPerRun}环
            🎡本轮收益：{(int)(decay * 100)}%
            ⏩跳过剩余：{state.SkipsRemaining}（用尽后需{config.RunRing.PaidSkipTianJing}仙玉）
            📋{state.CurrentTaskDesc}
            🛅提交：{state.SubmitHint}
            本环预览：修为+{cult} 灵石+{stone}
            ===============
            【提交跑环】【跳过跑环】【跑环重置】
            """;
    }

    public async Task<(bool Ok, string Reply)> SubmitRunRingAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var state = ParseState(p);
        EnsureWeek(state);
        if (state.RunIndex >= config.RunRing.WeeklyMaxRuns)
            return (false, "本周跑环次数已用完。");
        if (!CheckTask(p, state))
            return (false, $"未满足：{state.SubmitHint}");

        ApplyTaskCost(p, state);
        var decay = GetDecay(state.RunIndex);
        var (cult, stone) = GetRingReward(state.CurrentRing, decay);
        p.Cultivation += cult;
        p.SpiritStones += stone;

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
            EnsureTask(state);
        }

        SaveState(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        var tail = finishedRun
            ? state.RunIndex >= config.RunRing.WeeklyMaxRuns
                ? "\n🎉本周三轮跑环全部完成！"
                : $"\n🎊本轮百环完成！可开始第{state.RunIndex + 1}轮（收益衰减）。"
            : $"\n下一环：{state.CurrentTaskDesc}";
        return (true, $"🥰完成跑环！修为+{cult} 灵石+{stone}" + (bonus is null ? "" : $"\n{bonus}") + tail);
    }

    public async Task<(bool Ok, string Reply)> SkipRunRingAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var state = ParseState(p);
        EnsureWeek(state);
        if (state.RunIndex >= config.RunRing.WeeklyMaxRuns)
            return (false, "本周跑环次数已用完。");

        if (state.SkipsRemaining > 0)
            state.SkipsRemaining--;
        else
        {
            if (p.TianJing < config.RunRing.PaidSkipTianJing)
                return (false, $"免费跳过已用完，需要仙玉×{config.RunRing.PaidSkipTianJing}");
            p.TianJing -= config.RunRing.PaidSkipTianJing;
        }

        var decay = GetDecay(state.RunIndex);
        var (cult, stone) = GetRingReward(state.CurrentRing, decay);
        p.Cultivation += cult;
        p.SpiritStones += stone;
        state.CurrentRing++;
        if (state.CurrentRing > config.RunRing.RingsPerRun)
        {
            state.RunIndex++;
            state.CurrentRing = 1;
            state.SkipsRemaining = config.RunRing.FreeSkipsPerRun;
        }
        ClearTask(state);
        EnsureTask(state);
        SaveState(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"⏩跳过本环，修为+{cult} 灵石+{stone}\n{state.CurrentTaskDesc}");
    }

    public async Task<(bool Ok, string Reply)> ResetRunRingAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        p.RunRingJson = "";
        await db.SaveChangesAsync(cancellationToken);
        return (true, "跑环已重置（环数/轮次/本周进度），可重新开始。");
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
        "free" => true,
        _ => true
    };

    private void EnsureTask(RunRingState state)
    {
        if (!string.IsNullOrEmpty(state.CurrentTaskDesc)) return;
        var pool = config.RunRing.TaskPool;
        if (pool.Count == 0) return;
        var t = pool[Random.Shared.Next(pool.Count)];
        state.TaskType = t.Type;
        state.ItemKey = t.Item;
        state.NeedCount = t.Count > 0 ? t.Count : 1;
        state.NeedMinutes = t.Minutes > 0 ? t.Minutes : t.Count;
        state.CurrentTaskDesc = t.Desc;
        state.ExploreDone = false;
        state.LilianProgress = 0;
        state.AlchemyDone = 0;
        state.ForgeDone = 0;
        state.DungeonDone = 0;
        state.SubmitHint = t.Type switch
        {
            "submit_item" => $"需要 {config.GetItemName(t.Item!)}×{state.NeedCount}，集齐后【提交跑环】",
            "submit_spirit_stones" => $"捐献灵石×{state.NeedCount}",
            "afk_lilian" => $"累计历练 {state.NeedMinutes} 分钟（{state.LilianProgress}/{state.NeedMinutes}）",
            "explore_once" => "完成一次【探索#地图编号】",
            "alchemy_once" => "【炼丹#编号】1次",
            "forge_once" => "【锻造#编号】1次",
            "dungeon_once" => "通关副本后【领取副本】",
            "free" => "拜访委托人即可提交",
            _ => t.Desc
        };
        if (state.CurrentRing == 1 && state.SkipsRemaining <= 0)
            state.SkipsRemaining = config.RunRing.FreeSkipsPerRun;
    }

    private static void ClearTask(RunRingState state)
    {
        state.TaskType = "";
        state.ItemKey = null;
        state.CurrentTaskDesc = "";
        state.SubmitHint = "";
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

    private static RunRingState ParseState(Infrastructure.Data.Entities.PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.RunRingJson)) return new RunRingState { SkipsRemaining = 1 };
        try { return JsonSerializer.Deserialize<RunRingState>(p.RunRingJson, JsonOpts) ?? new(); }
        catch { return new RunRingState { SkipsRemaining = 1 }; }
    }

    private static void SaveState(Infrastructure.Data.Entities.PlayerEntity p, RunRingState s) =>
        p.RunRingJson = JsonSerializer.Serialize(s, JsonOpts);

    private sealed class RunRingState
    {
        public string WeekKey { get; set; } = "";
        public int RunIndex { get; set; }
        public int CurrentRing { get; set; } = 1;
        public int SkipsRemaining { get; set; } = 1;
        public string TaskType { get; set; } = "";
        public string? ItemKey { get; set; }
        public int NeedCount { get; set; }
        public int NeedMinutes { get; set; }
        public int LilianProgress { get; set; }
        public bool ExploreDone { get; set; }
        public int AlchemyDone { get; set; }
        public int ForgeDone { get; set; }
        public int DungeonDone { get; set; }
        public string CurrentTaskDesc { get; set; } = "";
        public string SubmitHint { get; set; } = "";
    }
}
