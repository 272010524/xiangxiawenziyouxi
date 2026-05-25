using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Core.Cooldown;
using Xiuxian.Game.Abstractions.Daily;
using Xiuxian.Game.Abstractions.Fishing;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Fishing;

public sealed class FishingService(
    XiuxianDbContext db,
    GameConfigStore config,
    IDailyService daily,
    ICooldownService cooldown) : IFishingService
{
    public async Task<string> ShowFishingAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        ResetDaily(p);
        var zones = string.Join("\n", config.Fishing.Zones.Select(z =>
            $"{z.Id}.【{z.Name}】需Lv.{z.MinLevel}"));
        return $"""
            =====🧙钓鱼🧙=====
            今日次数：{p.FishingCountToday}/{config.Fishing.DailyLimit}
            {zones}
            =================
            【抛竿#水域编号】开始钓鱼
            """;
    }

    public async Task<(bool Ok, string Reply)> CastAsync(string wxId, int zoneId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        ResetDaily(p);
        if (p.FishingCountToday >= config.Fishing.DailyLimit)
            return (false, "今日钓鱼次数已用完");
        var zone = config.Fishing.Zones.FirstOrDefault(z => z.Id == zoneId);
        if (zone is null) return (false, "水域不存在");
        if (p.Level < zone.MinLevel) return (false, $"需要 Lv.{zone.MinLevel}");
        var (cdOk, cdErr) = cooldown.TryUse(p, "fishing", config.Cooldowns.FishingSeconds);
        if (!cdOk) return (false, cdErr ?? "抛竿冷却中");
        p.FishingCountToday++;
        var reward = RollReward();
        string msg;
        if (reward.IsStones)
        {
            var amt = Random.Shared.Next(reward.Min, reward.Max + 1);
            p.SpiritStones += amt;
            msg = $"灵石+{amt}";
        }
        else
        {
            var inv = InventoryHelper.Parse(p.InventoryJson);
            var amt = Random.Shared.Next(reward.Min, reward.Max + 1);
            InventoryHelper.Add(inv, reward.Item, amt);
            InventoryHelper.Save(p, inv);
            msg = $"{config.GetItemName(reward.Item)}×{amt}";
        }
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await daily.RecordTaskAsync(wxId, "fishing", 1, cancellationToken);
        var flavor = Random.Shared.Next(3) switch
        {
            0 => "鱼漂猛沉，你奋力一提！",
            1 => "水面涟漪荡漾，有大鱼上钩！",
            _ => "静待半晌，终于有所收获。"
        };
        return (true, $"🎣【{zone.Name}】{flavor}\n获得 {msg}");
    }

    private FishingReward RollReward()
    {
        var pool = config.Fishing.Rewards;
        var total = pool.Sum(r => r.Weight);
        var roll = Random.Shared.Next(total);
        var acc = 0;
        foreach (var r in pool)
        {
            acc += r.Weight;
            if (roll < acc) return r;
        }
        return pool[0];
    }

    private void ResetDaily(Infrastructure.Data.Entities.PlayerEntity p)
    {
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        if (p.FishingDailyDate != today)
        {
            p.FishingDailyDate = today;
            p.FishingCountToday = 0;
        }
    }
}
