using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Daily;
using Xiuxian.Game.Abstractions.Farm;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Farm;

public sealed class FarmService(XiuxianDbContext db, GameConfigStore config, IDailyService daily) : IFarmService
{
    public async Task<string> ShowFarmAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var state = FarmStateHelper.Load(p);
        var maxPlots = FarmStateHelper.GetMaxPlots(p, config.CaveGarden);
        var seedLines = config.CaveGarden.Seeds.Select(s =>
        {
            var cnt = InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), s.Key);
            return $"🌱{s.Name}:{cnt}颗";
        });
        var plotLines = Enumerable.Range(1, maxPlots).Select(i =>
        {
            var plot = state.Plots.FirstOrDefault(x => x.Slot == i);
            if (plot is null) return $"🌾{i}.无种植";
            var seed = config.CaveGarden.Seeds.FirstOrDefault(s => s.Key == plot.SeedKey);
            var hours = seed is null ? 24 : FarmStateHelper.GetGrowHours(p, seed, config.CaveGarden);
            var ready = FarmStateHelper.IsReady(plot, hours);
            var left = plot.PlantedAt.AddHours(hours) - DateTimeOffset.UtcNow;
            var status = ready ? "✅可收获" : $"⏳{(int)left.TotalHours}时{left.Minutes}分";
            return $"🌾{i}.{seed?.Name ?? plot.SeedKey} {status}";
        });
        return $"""
            =====🧙种植🧙=====
            🌾种植等级：{p.FarmLevel}  灵田：{maxPlots}格
            {string.Join("\n", seedLines)}
            ---- 灵田 ----
            {string.Join("\n", plotLines)}
            =================
            【种植#编号#种子key】【一键收获】【领取种子】
            key: seed_stone/seed_cult/seed_insight/seed_stone_big/seed_cult_big
            """;
    }

    public async Task<(bool Ok, string Reply)> PlantAsync(
        string wxId, int slot, string seedKey, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var maxPlots = FarmStateHelper.GetMaxPlots(p, config.CaveGarden);
        if (slot < 1 || slot > maxPlots) return (false, $"灵田编号 1-{maxPlots}");
        var seed = config.CaveGarden.Seeds.FirstOrDefault(s =>
            s.Key.Equals(seedKey, StringComparison.OrdinalIgnoreCase) || s.Name == seedKey);
        if (seed is null) return (false, "种子不存在");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (InventoryHelper.Get(inv, seed.Key) < 1)
            return (false, $"需要{seed.Name}×1");
        var state = FarmStateHelper.Load(p);
        if (state.Plots.Any(x => x.Slot == slot))
            return (false, "该格已有种植");
        inv[seed.Key] = InventoryHelper.Get(inv, seed.Key) - 1;
        if (inv[seed.Key] <= 0) inv.Remove(seed.Key);
        state.Plots.Add(new FarmPlot { Slot = slot, SeedKey = seed.Key, PlantedAt = DateTimeOffset.UtcNow });
        FarmStateHelper.Save(p, state);
        InventoryHelper.Save(p, inv);
        var hours = FarmStateHelper.GetGrowHours(p, seed, config.CaveGarden);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await daily.RecordTaskAsync(wxId, "plant", 1, cancellationToken);
        return (true, $"🌱#{slot} 种下【{seed.Name}】，约{hours}小时后成熟");
    }

    public async Task<(bool Ok, string Reply)> HarvestAllAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var state = FarmStateHelper.Load(p);
        if (state.Plots.Count == 0) return (false, "没有种植");
        long cult = 0, stones = 0, insight = 0;
        var harvested = 0;
        var remain = new List<FarmPlot>();
        foreach (var plot in state.Plots)
        {
            var seed = config.CaveGarden.Seeds.FirstOrDefault(s => s.Key == plot.SeedKey);
            if (seed is null) continue;
            var hours = FarmStateHelper.GetGrowHours(p, seed, config.CaveGarden);
            if (!FarmStateHelper.IsReady(plot, hours))
            {
                remain.Add(plot);
                continue;
            }
            cult += seed.Rewards.GetValueOrDefault("cultivation");
            stones += seed.Rewards.GetValueOrDefault("spiritStones");
            insight += seed.Rewards.GetValueOrDefault("insight");
            harvested++;
        }
        if (harvested == 0) return (false, "暂无成熟作物");
        p.Cultivation += cult;
        p.SpiritStones += stones;
        p.Insight += insight;
        state.Plots = remain;
        if (harvested >= 3) p.FarmLevel = Math.Min(10, p.FarmLevel + 1);
        FarmStateHelper.Save(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🌾收获×{harvested} 修为+{cult} 灵石+{stones} 感悟+{insight}");
    }

    public async Task<(bool Ok, string Reply)> ClaimDailySeedsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var state = FarmStateHelper.Load(p);
        var today = FarmStateHelper.TodayKey();
        if (state.LastSeedClaimDay == today) return (false, "今日种子已领取");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var keys = new[] { "seed_stone", "seed_cult", "seed_insight" };
        for (var i = 0; i < config.CaveGarden.DailyFreeSeeds; i++)
        {
            var k = keys[i % keys.Length];
            InventoryHelper.Add(inv, k, 1);
        }
        state.LastSeedClaimDay = today;
        FarmStateHelper.Save(p, state);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🌱领取每日种子×{config.CaveGarden.DailyFreeSeeds}");
    }
}
