using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Daily;
using Xiuxian.Game.Abstractions.Dungeons;
using Xiuxian.Game.Abstractions.RunRing;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Dungeons;

public sealed class DungeonService(XiuxianDbContext db, GameConfigStore config, IDailyService daily, IRunRingService runRing) : IDungeonService
{
    public async Task<string> ListDungeonsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        ResetDailyIfNeeded(p);
        await db.SaveChangesAsync(cancellationToken);
        var power = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config).CombatPower;
        var lines = config.Dungeons.Dungeons.Select(d =>
            $"{d.Id}.【{d.Name}】BOSS战力{d.BossPower} 需Lv.{d.MinLevel} {(power >= d.BossPower ? "✅可挑战" : "❌战力不足")}");
        return $"""
            =====副本列表=====
            今日次数：{p.DungeonRunsToday}/{config.Dungeons.DailyLimit}
            战力：{power}
            {string.Join("\n", lines)}
            ===============
            【进入副本#编号】挑战（自动战斗）
            【领取副本】领取通关奖励
            """;
    }

    public async Task<(bool Ok, string Reply)> EnterDungeonAsync(string wxId, int dungeonId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        ResetDailyIfNeeded(p);
        if (p.DungeonRunsToday >= config.Dungeons.DailyLimit)
            return (false, $"今日副本次数已用完（{config.Dungeons.DailyLimit}次）");
        var d = config.Dungeons.Dungeons.FirstOrDefault(x => x.Id == dungeonId);
        if (d is null) return (false, "副本不存在");
        if (p.Level < d.MinLevel) return (false, $"需要 Lv.{d.MinLevel}");
        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        if (snap.CombatPower < d.BossPower)
            return (false, $"战力不足：{snap.CombatPower}/{d.BossPower}");
        p.DungeonRunsToday++;
        p.PendingDungeonId = dungeonId;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"""
            ⚔挑战【{d.Name}】成功！
            🗡造成毁灭性打击，BOSS灰飞烟灭
            发送【领取副本】领取奖励
            """);
    }

    public async Task<(bool Ok, string Reply)> ClaimDungeonAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.PendingDungeonId is null) return (false, "没有待领取的副本奖励");
        var d = config.Dungeons.Dungeons.FirstOrDefault(x => x.Id == p.PendingDungeonId);
        if (d is null) return (false, "副本数据异常");
        p.Cultivation += d.Rewards.GetValueOrDefault("cultivation");
        p.SpiritStones += d.Rewards.GetValueOrDefault("spiritStones");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        foreach (var (k, v) in d.Rewards)
        {
            if (k is "cultivation" or "spiritStones") continue;
            if (v > 0) InventoryHelper.Add(inv, k, (int)v);
        }
        InventoryHelper.Save(p, inv);
        p.PendingDungeonId = null;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await daily.RecordTaskAsync(wxId, "dungeon", 1, cancellationToken);
        await runRing.RecordDungeonClearAsync(wxId, cancellationToken);
        return (true, $"🎁领取【{d.Name}】奖励：修为+{d.Rewards.GetValueOrDefault("cultivation")} 灵石+{d.Rewards.GetValueOrDefault("spiritStones")}");
    }

    private void ResetDailyIfNeeded(Infrastructure.Data.Entities.PlayerEntity p)
    {
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        if (p.DungeonDailyDate != today)
        {
            p.DungeonDailyDate = today;
            p.DungeonRunsToday = 0;
        }
    }
}
