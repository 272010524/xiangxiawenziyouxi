using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Daily;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Daily;

public sealed class DailyService(XiuxianDbContext db, GameConfigStore config) : IDailyService
{
    public async Task<string> ShowDailyAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var state = DailyStateHelper.Load(p, config);
        var points = DailyStateHelper.TotalPoints(state, config);
        var lines = config.DailyTasks.Tasks.Select(t =>
        {
            var c = state.Progress.GetValueOrDefault(t.Key);
            return $"{t.Name}（{Math.Min(c, t.MaxCount)}/{t.MaxCount}）";
        });
        return $"""
            =====🧙日常任务🧙=====
            {string.Join("\n", lines)}
            =================
            活跃进度：{points}%
            【领取日常】达40/70/100领取
            【日常提醒】【签到】
            """;
    }

    public async Task<string> ShowReminderAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var state = DailyStateHelper.Load(p, config);
        var points = DailyStateHelper.TotalPoints(state, config);
        var pending = config.DailyTasks.Tasks
            .Where(t => state.Progress.GetValueOrDefault(t.Key) < t.MaxCount)
            .Select(t => $"·{t.Name}");
        var claimed = state.ClaimedMilestones.Count == config.DailyTasks.Milestones.Count ? "✅" : "未完成";
        return $"""
            =====🧙日常提醒🧙=====
            当前活跃：{points}%
            待完成：
            {(pending.Any() ? string.Join("\n", pending) : "全部完成")}
            日常奖励：{claimed}
            """;
    }

    public async Task<(bool Ok, string Reply)> ClaimMilestonesAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var state = DailyStateHelper.Load(p, config);
        var points = DailyStateHelper.TotalPoints(state, config);
        var rewards = new List<string>();
        var inv = InventoryHelper.Parse(p.InventoryJson);
        foreach (var m in config.DailyTasks.Milestones.OrderBy(x => x.Points))
        {
            if (points < m.Points || state.ClaimedMilestones.Contains(m.Points)) continue;
            p.Cultivation += m.Cultivation;
            p.SpiritStones += m.SpiritStones;
            if (!string.IsNullOrEmpty(m.Chest)) InventoryHelper.Add(inv, m.Chest!, 1);
            if (m.RankPoints > 0) p.LundaoScore += m.RankPoints;
            state.ClaimedMilestones.Add(m.Points);
            rewards.Add($"{m.Points}活跃→修为{m.Cultivation}灵石{m.SpiritStones}");
        }
        if (rewards.Count == 0)
            return (false, $"无可领取（活跃{points}%，已领档位：{string.Join(",", state.ClaimedMilestones)}）");
        InventoryHelper.Save(p, inv);
        DailyStateHelper.Save(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🎁领取成功：\n{string.Join("\n", rewards)}");
    }

    public async Task<(bool Ok, string Reply)> SignInAsync(string wxId, CancellationToken cancellationToken = default)
    {
        await RecordTaskAsync(wxId, "signin", 1, cancellationToken);
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var bonus = 1000 + p.Level * 50L;
        p.SpiritStones += bonus;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"📅签到成功！灵石+{bonus}，日常活跃+10");
    }

    public async Task RecordTaskAsync(string wxId, string taskKey, int count = 1, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return;
        var state = DailyStateHelper.Load(p, config);
        var def = config.DailyTasks.Tasks.FirstOrDefault(t => t.Key == taskKey);
        if (def is null) return;
        var cur = state.Progress.GetValueOrDefault(taskKey);
        if (cur >= def.MaxCount) return;
        state.Progress[taskKey] = Math.Min(def.MaxCount, cur + count);
        DailyStateHelper.Save(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<string?> BuildReminderBroadcastAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<string?>("""
            📢【日常提醒】活跃奖励与签到别忘了！
            发送【日常】【领取日常】【签到】
            """);
}
