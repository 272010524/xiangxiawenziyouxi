using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.RunRing;
using Xiuxian.Game.Content;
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
        EnsureTask(state);
        var decay = state.RunIndex < config.RunRing.RewardDecay.Count
            ? config.RunRing.RewardDecay[state.RunIndex]
            : 0.2;
        return $"""
            =====跑环=====
            本周第{state.RunIndex + 1}轮 第{state.CurrentRing}/{config.RunRing.RingsPerRun}环
            收益比例：{(int)(decay * 100)}%
            📋{state.CurrentTaskDesc}
            🛅提交：{state.SubmitHint}
            ===============
            【提交跑环】完成后领取本环奖励
            【跑环重置】每周一重置（管理员）
            """;
    }

    public async Task<(bool Ok, string Reply)> SubmitRunRingAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var state = ParseState(p);
        if (!CheckTask(p, state))
            return (false, $"未满足：{state.SubmitHint}");
        if (state.TaskType == "submit_item" && state.ItemKey is not null)
        {
            var inv = InventoryHelper.Parse(p.InventoryJson);
            inv[state.ItemKey] = InventoryHelper.Get(inv, state.ItemKey) - state.NeedCount;
            if (inv[state.ItemKey] <= 0) inv.Remove(state.ItemKey);
            InventoryHelper.Save(p, inv);
        }
        var decay = state.RunIndex < config.RunRing.RewardDecay.Count
            ? config.RunRing.RewardDecay[state.RunIndex]
            : 0.2;
        var cult = (long)(2000 * state.CurrentRing * decay);
        var stones = (long)(1000 * state.CurrentRing * decay);
        p.Cultivation += cult;
        p.SpiritStones += stones;
        state.CurrentRing++;
        if (state.CurrentRing > config.RunRing.RingsPerRun)
        {
            state.RunIndex++;
            state.CurrentRing = 1;
        }
        EnsureTask(state);
        SaveState(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🥰完成跑环！修为+{cult} 灵石+{stones}\n下一环：{state.CurrentTaskDesc}");
    }

    public async Task<(bool Ok, string Reply)> ResetRunRingAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        p.RunRingJson = "";
        await db.SaveChangesAsync(cancellationToken);
        return (true, "跑环已重置，可重新开始。");
    }

    private bool CheckTask(Infrastructure.Data.Entities.PlayerEntity p, RunRingState state)
    {
        var inv = InventoryHelper.Parse(p.InventoryJson);
        return state.TaskType switch
        {
            "submit_item" => InventoryHelper.Get(inv, state.ItemKey!) >= state.NeedCount,
            _ => true
        };
    }

    private void EnsureTask(RunRingState state)
    {
        if (!string.IsNullOrEmpty(state.CurrentTaskDesc)) return;
        var pool = config.RunRing.TaskPool;
        if (pool.Count == 0) return;
        var t = pool[Random.Shared.Next(pool.Count)];
        state.TaskType = t.Type;
        state.ItemKey = t.Item;
        state.NeedCount = t.Count;
        state.CurrentTaskDesc = t.Desc;
        state.SubmitHint = t.Type switch
        {
            "submit_item" => $"需要 {config.GetItemName(t.Item!)}×{t.Count}",
            _ => t.Desc
        };
        if (t.Type == "submit_item")
            state.SubmitHint += "，集齐后【提交跑环】";
    }

    private static RunRingState ParseState(Infrastructure.Data.Entities.PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.RunRingJson)) return new RunRingState();
        try { return JsonSerializer.Deserialize<RunRingState>(p.RunRingJson, JsonOpts) ?? new(); }
        catch { return new RunRingState(); }
    }

    private static void SaveState(Infrastructure.Data.Entities.PlayerEntity p, RunRingState s) =>
        p.RunRingJson = JsonSerializer.Serialize(s, JsonOpts);

    private sealed class RunRingState
    {
        public int RunIndex { get; set; }
        public int CurrentRing { get; set; } = 1;
        public string TaskType { get; set; } = "";
        public string? ItemKey { get; set; }
        public int NeedCount { get; set; }
        public string CurrentTaskDesc { get; set; } = "";
        public string SubmitHint { get; set; } = "";
    }
}
