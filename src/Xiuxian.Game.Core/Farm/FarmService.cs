using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Daily;
using Xiuxian.Game.Abstractions.Farm;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Farm;

public sealed class FarmService(XiuxianDbContext db, IDailyService daily) : IFarmService
{
    private static readonly Dictionary<string, string> SeedNames = new()
    {
        ["seed_stone"] = "灵石种子",
        ["seed_cult"] = "修为种子",
        ["seed_insight"] = "感悟种子",
        ["seed_stone_big"] = "灵石种子·大",
        ["seed_cult_big"] = "修为种子·大",
        ["seed_insight_big"] = "感悟种子·大",
        ["seed_herb"] = "灵植种子",
        ["seed_herb_big"] = "灵植种子·大",
        ["seed_soul"] = "灵魂种子",
        ["seed_soul_big"] = "灵魂种子·大"
    };

    public async Task<string> ShowFarmAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var state = FarmStateHelper.Load(p);
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var maxPlots = GetMaxPlots(p.CaveLevel);
        var plotLines = Enumerable.Range(1, 10).Select(i =>
        {
            var plot = state.Plots.FirstOrDefault(x => x.Slot == i);
            if (plot is not null)
            {
                var left = plot.PlantedAt.AddHours(24) - DateTimeOffset.UtcNow;
                return $"🌾{i}.{SeedDisplay(plot.SeedKey)}（离收获还有{FormatLeft(left)}）";
            }
            var suffix = i > maxPlots ? " （升级洞府开通）" : "";
            return $"🌾{i}.无种植{suffix}";
        });
        return $"""
            @{p.NickName ?? p.Id.ToString()}
            =====🧙种植🧙=====
            🌾种植等级：{p.FarmLevel}  灵田：{maxPlots}块
            🌱灵石种子:{InventoryHelper.Get(inv, "seed_stone")}颗
            🌱修为种子:{InventoryHelper.Get(inv, "seed_cult")}颗
            🌱感悟种子:{InventoryHelper.Get(inv, "seed_insight")}颗
            🌱灵植种子：{InventoryHelper.Get(inv, "seed_herb")}颗
            🌱灵魂种子：{InventoryHelper.Get(inv, "seed_soul")}颗
            🌱灵石种子·大:{InventoryHelper.Get(inv, "seed_stone_big")}颗
            🌱修为种子·大:{InventoryHelper.Get(inv, "seed_cult_big")}颗
            🌱感悟种子·大:{InventoryHelper.Get(inv, "seed_insight_big")}颗
            🌱灵植种子·大：{InventoryHelper.Get(inv, "seed_herb_big")}颗
            🌱灵魂种子·大：{InventoryHelper.Get(inv, "seed_soul_big")}颗
            ----------------------
            {string.Join("\n", plotLines)}
            ================
            【种植#编号#XX种子】指定编号种植种子,优先种植大种子
            【一键种植#XX种子】种植所有该类型的种子,优先种植大种子
            【一键收获】获得种植奖励
            【领取种子】每日签到领取种子
            【购买种子#数量】购买随机1个种子,每次需要💎50绑定仙玉
            """;
    }

    public async Task<(bool Ok, string Reply)> PlantAsync(string wxId, int slot, string seedKey, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var maxPlots = GetMaxPlots(p.CaveLevel);
        if (slot < 1 || slot > maxPlots) return (false, $"@{p.NickName ?? p.Id.ToString()}\n❌灵田未开启，请升级洞府");
        var key = NormalizeSeed(seedKey, p);
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (InventoryHelper.Get(inv, key) < 1) return (false, $"@{p.NickName ?? p.Id.ToString()}\n❌暂无该种子，请及时获取！");
        var state = FarmStateHelper.Load(p);
        if (state.Plots.Any(x => x.Slot == slot)) return (false, $"@{p.NickName ?? p.Id.ToString()}\n❌该灵田已有种植");
        inv[key]--;
        state.Plots.Add(new FarmPlot { Slot = slot, SeedKey = key, PlantedAt = DateTimeOffset.UtcNow });
        FarmStateHelper.Save(p, state);
        InventoryHelper.Save(p, inv);
        await db.SaveChangesAsync(cancellationToken);
        await daily.RecordTaskAsync(wxId, "plant", 1, cancellationToken);
        return (true, await FormatPlotsAsync(p.WxId, cancellationToken));
    }

    public async Task<(bool Ok, string Reply)> PlantAllAsync(string wxId, string seedKey, string? herbName = null, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var state = FarmStateHelper.Load(p);
        var maxPlots = GetMaxPlots(p.CaveLevel);
        var planted = 0;
        foreach (var slot in Enumerable.Range(1, maxPlots).Where(i => state.Plots.All(x => x.Slot != i)))
        {
            var key = NormalizeSeed(seedKey, p);
            if (InventoryHelper.Get(inv, key) < 1) break;
            inv[key]--;
            state.Plots.Add(new FarmPlot { Slot = slot, SeedKey = key, PlantedAt = DateTimeOffset.UtcNow });
            planted++;
        }
        if (planted == 0 && state.Plots.Count >= maxPlots) return (false, $"@{p.NickName ?? p.Id.ToString()}\n❌暂无空余灵田，请升级洞府或则收获后再种植！");
        if (planted == 0) return (false, $"@{p.NickName ?? p.Id.ToString()}\n❌暂无该种子，请及时获取！");
        FarmStateHelper.Save(p, state);
        InventoryHelper.Save(p, inv);
        await db.SaveChangesAsync(cancellationToken);
        return (true, await FormatPlotsAsync(wxId, cancellationToken));
    }

    public async Task<(bool Ok, string Reply)> HarvestAllAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var state = FarmStateHelper.Load(p);
        if (state.Plots.Count == 0) return (false, $"@{p.NickName ?? p.Id.ToString()}\n❌暂无种植，无法获取收获！");
        var ready = state.Plots.Where(x => DateTimeOffset.UtcNow >= x.PlantedAt.AddHours(24)).ToList();
        if (ready.Count == 0)
        {
            var minLeft = state.Plots.Min(x => x.PlantedAt.AddHours(24) - DateTimeOffset.UtcNow);
            return (false, $"@{p.NickName ?? p.Id.ToString()}\n❌未到收获时间，离最早成熟收获还有{FormatLeft(minLeft)}");
        }
        var inv = InventoryHelper.Parse(p.InventoryJson);
        long cult = 0, insight = 0, stones = 0;
        var herbRewards = new Dictionary<string, int>();
        var soul = 0;
        foreach (var plot in ready)
        {
            var big = plot.SeedKey.EndsWith("_big", StringComparison.Ordinal);
            var pct = p.Level < 161 ? (big ? 0.015 : 0.005) : (big ? 0.006 : 0.002);
            var expBase = Math.Max(100, p.Level * p.Level * 100L);
            switch (plot.SeedKey)
            {
                case "seed_cult":
                case "seed_cult_big": cult += (long)(expBase * pct); break;
                case "seed_insight":
                case "seed_insight_big": insight += (long)(expBase * pct); break;
                case "seed_stone":
                case "seed_stone_big": stones += p.Level < 161 ? (big ? 30000 : 5000) : (big ? 100000 : 20000); break;
                case "seed_soul":
                case "seed_soul_big": soul += big ? 15 : 5; break;
                default: herbRewards["双生花"] = herbRewards.GetValueOrDefault("双生花") + (big ? 20 : 5); break;
            }
        }
        p.Cultivation += cult;
        p.Insight += insight;
        p.SpiritStones += stones;
        foreach (var (k, v) in herbRewards) InventoryHelper.Add(inv, k, v);
        state.Plots = state.Plots.Except(ready).ToList();
        FarmStateHelper.Save(p, state);
        InventoryHelper.Save(p, inv);
        await db.SaveChangesAsync(cancellationToken);
        var parts = new List<string>();
        if (cult > 0) parts.Add($"修为共计{cult}");
        if (insight > 0) parts.Add($"感悟{insight}");
        if (stones > 0) parts.Add($"灵石{stones}");
        foreach (var (k, v) in herbRewards) parts.Add($"{k}{v}个");
        if (soul > 0) parts.Add($"魂力+{soul}");
        return (true, $"@{p.NickName ?? p.Id.ToString()}\n🌾获得{string.Join("❗️", parts)}❗️");
    }

    public async Task<(bool Ok, string Reply)> ClaimDailySeedsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var state = FarmStateHelper.Load(p);
        var today = FarmStateHelper.TodayKey();
        if (state.LastSeedClaimDay == today) return (false, $"@{p.NickName ?? p.Id.ToString()}\n❌今日种子已领取");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        InventoryHelper.Add(inv, "seed_cult", 1);
        InventoryHelper.Add(inv, "seed_insight", 1);
        InventoryHelper.Add(inv, "seed_stone", 1);
        if (Random.Shared.Next(30) == 0) InventoryHelper.Add(inv, "seed_herb", 1);
        state.LastSeedClaimDay = today;
        FarmStateHelper.Save(p, state);
        InventoryHelper.Save(p, inv);
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"@{p.NickName ?? p.Id.ToString()}\n📅签到成功！赠送灵石{Random.Shared.Next(3000, 8000)}，赠送修为种子1，感悟种子1，灵石种子1！");
    }

    public async Task<(bool Ok, string Reply)> GmAcceleratePlotAsync(
        string wxId,
        int slot,
        int hours,
        CancellationToken cancellationToken = default)
    {
        if (slot <= 0) return (false, "❌灵田编号错误");
        if (hours <= 0) return (false, "❌速成小时数必须大于0");
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");

        var state = FarmStateHelper.Load(p);
        var plot = state.Plots.FirstOrDefault(x => x.Slot == slot);
        if (plot is null) return (false, $"@{p.NickName ?? p.Id.ToString()}\n❌该灵田暂无种植");

        plot.PlantedAt = plot.PlantedAt.AddHours(-hours);
        FarmStateHelper.Save(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return await HarvestAllAsync(wxId, cancellationToken);
    }

    private async Task<string> FormatPlotsAsync(string wxId, CancellationToken ct)
    {
        var p = await db.Players.AsNoTracking().FirstAsync(x => x.WxId == wxId, ct);
        var state = FarmStateHelper.Load(p);
        var maxPlots = GetMaxPlots(p.CaveLevel);
        var lines = Enumerable.Range(1, 10).Select(i =>
        {
            var plot = state.Plots.FirstOrDefault(x => x.Slot == i);
            if (plot is not null) return $"🌾{i}.{SeedDisplay(plot.SeedKey)}（离收获还有23小时59分59秒）";
            return $"🌾{i}.无种植{(i > maxPlots ? " （升级洞府开通）" : "")}";
        });
        return $"@{p.NickName ?? p.Id.ToString()}\n{string.Join("\n", lines)}";
    }

    private static int GetMaxPlots(int caveLevel) => Math.Min(10, Math.Max(1, caveLevel / 2 + 1));
    private static string SeedDisplay(string key) => SeedNames.TryGetValue(key, out var n) ? n : key;
    private static string NormalizeSeed(string seedKey, Xiuxian.Infrastructure.Data.Entities.PlayerEntity p)
    {
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var baseKey = seedKey switch
        {
            "修为种子" => "seed_cult",
            "感悟种子" => "seed_insight",
            "灵石种子" => "seed_stone",
            "灵植种子" => "seed_herb",
            "灵魂种子" => "seed_soul",
            _ => seedKey
        };
        var big = baseKey + "_big";
        return InventoryHelper.Get(inv, big) > 0 ? big : baseKey;
    }
    private static string FormatLeft(TimeSpan t) => $"{Math.Max(0, (int)t.TotalHours)}小时{Math.Max(0, t.Minutes)}分{Math.Max(0, t.Seconds)}秒";
}
