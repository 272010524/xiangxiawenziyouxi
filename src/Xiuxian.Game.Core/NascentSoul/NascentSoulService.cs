using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Core.Cooldown;
using Xiuxian.Game.Abstractions.NascentSoul;
using Xiuxian.Game.Abstractions.RunRing;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.NascentSoul;

public sealed class NascentSoulService(
    XiuxianDbContext db,
    GameConfigStore config,
    IRunRingService runRing,
    ICooldownService cooldown) : INascentSoulService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public async Task<string> ShowNascentSoulAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        if (p.Level < config.NascentSoul.MinPlayerLevel)
            return $"需 Lv.{config.NascentSoul.MinPlayerLevel} 凝结元婴后方可使用。";
        var s = Parse(p);
        var tierName = config.NascentSoul.RealmTiers.FirstOrDefault(t => t.Tier == s.RealmTier)?.Name ?? "未凝练";
        ResetExploreDaily(p, s);
        return $"""
            =====🧙元婴分身🧙=====
            📶元婴等级：{s.Level}
            👶元婴境界：{tierName}
            ⚡神力：{s.DivinePower}/{config.NascentSoul.MaxDivinePower}
            🔍今日探索：{s.ExploresToday}/{config.NascentSoul.DailyExploreLimit}
            ===============
            【元婴升级】【元婴凝练】
            【探索#地图编号】【仙缘】【鉴定仙缘】
            """;
    }

    public async Task<(bool Ok, string Reply)> LevelUpNascentAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequireNascentPlayer(wxId, cancellationToken);
        if (p.player is null) return (false, p.error!);
        var s = Parse(p.player);
        var cost = config.NascentSoul.LevelUpCostCultivation * s.Level;
        if (p.player.Cultivation < cost) return (false, $"修为不足：{p.player.Cultivation}/{cost}");
        p.player.Cultivation -= cost;
        s.Level++;
        s.DivinePower = Math.Min(config.NascentSoul.MaxDivinePower, s.DivinePower + Random.Shared.Next(60, 66));
        Save(p.player, s);
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"📶元婴升级至 Lv.{s.Level}，神识+随机，神力{s.DivinePower}");
    }

    public async Task<(bool Ok, string Reply)> RefineRealmAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequireNascentPlayer(wxId, cancellationToken);
        if (p.player is null) return (false, p.error!);
        var s = Parse(p.player);
        var next = config.NascentSoul.RealmTiers.FirstOrDefault(t => t.Tier == s.RealmTier + 1);
        if (next is null) return (false, "已达最高元婴境界");
        var inv = InventoryHelper.Parse(p.player.InventoryJson);
        var have = InventoryHelper.Get(inv, "huayingdan");
        if (have < next.Pills) return (false, $"需要化婴丹×{next.Pills}（当前{have}）");
        inv["huayingdan"] = have - next.Pills;
        if (inv["huayingdan"] <= 0) inv.Remove("huayingdan");
        InventoryHelper.Save(p.player, inv);
        s.RealmTier = next.Tier;
        Save(p.player, s);
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"✨元婴凝练成功！【{next.Name}】");
    }

    public async Task<(bool Ok, string Reply)> ExploreAsync(string wxId, int mapId, CancellationToken cancellationToken = default)
    {
        var p = await RequireNascentPlayer(wxId, cancellationToken);
        if (p.player is null) return (false, p.error!);
        var (cdOk, cdErr) = cooldown.TryUse(p.player, "explore", config.Cooldowns.ExploreSeconds);
        if (!cdOk) return (false, cdErr ?? "探索冷却中");
        var map = config.Maps.Maps.FirstOrDefault(m => m.Id == mapId);
        if (map is null) return (false, "地图不存在");
        if (p.player.Level < map.UnlockLevel) return (false, $"需要 Lv.{map.UnlockLevel}");
        var s = Parse(p.player);
        ResetExploreDaily(p.player, s);
        if (s.ExploresToday >= config.NascentSoul.DailyExploreLimit)
            return (false, "今日探索次数已用完");
        if (s.DivinePower < config.NascentSoul.ExploreCostDivinePower)
            return (false, "神力不足");
        s.DivinePower -= config.NascentSoul.ExploreCostDivinePower;
        s.ExploresToday++;
        var cult = Random.Shared.Next(500, 2000) * Math.Max(1, s.Level);
        p.player.Cultivation += cult;
        var inv = InventoryHelper.Parse(p.player.InventoryJson);
        var roll = Random.Shared.Next(100);
        string extra;
        if (roll < 15)
        {
            InventoryHelper.Add(inv, config.XianYuan.UnidentifiedItem, 1);
            extra = "获得未鉴定的仙缘×1";
        }
        else if (roll < 40)
        {
            InventoryHelper.Add(inv, "lingcao", Random.Shared.Next(2, 8));
            extra = "意外摘取灵草";
        }
        else
        {
            extra = "偶遇云游修士，切磋获益";
        }
        InventoryHelper.Save(p.player, inv);
        Save(p.player, s);
        p.player.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await runRing.RecordExploreAsync(wxId, cancellationToken);
        return (true, $"🔍元婴在【{map.Name}】探索\n💬{extra}\n🥗修为+{cult} 神力-{config.NascentSoul.ExploreCostDivinePower}");
    }

    public async Task<string> ShowXianYuanAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var collected = ParseXianYuan(p.XianYuanJson);
        if (collected.Count == 0)
            return "=====仙缘=====\n暂无收集，探索或鉴定可获得。\n【鉴定仙缘】";
        var lines = collected.Select(id =>
        {
            var e = config.XianYuan.Entries.FirstOrDefault(x => x.Id == id);
            return e is null ? id : $"·{e.Name}（{e.Bonus}）";
        });
        return $"=====仙缘（{collected.Count}）=====\n{string.Join("\n", lines)}\n【鉴定仙缘】";
    }

    public async Task<(bool Ok, string Reply)> IdentifyXianYuanAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var key = config.XianYuan.UnidentifiedItem;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (InventoryHelper.Get(inv, key) < 1) return (false, "背包没有未鉴定的仙缘");
        inv[key] = InventoryHelper.Get(inv, key) - 1;
        if (inv[key] <= 0) inv.Remove(key);
        InventoryHelper.Save(p, inv);
        var pool = config.XianYuan.Entries;
        if (pool.Count == 0) return (false, "仙缘配置为空");
        var pick = pool[Random.Shared.Next(pool.Count)];
        var list = ParseXianYuan(p.XianYuanJson);
        if (!list.Contains(pick.Id)) list.Add(pick.Id);
        p.XianYuanJson = JsonSerializer.Serialize(list);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🎁鉴定成功：【{pick.Name}】{pick.Bonus}（永久收集）");
    }

    private async Task<(Infrastructure.Data.Entities.PlayerEntity? player, string? error)> RequireNascentPlayer(
        string wxId, CancellationToken ct)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (null, "请先【注册】");
        if (p.Level < config.NascentSoul.MinPlayerLevel)
            return (null, $"需 Lv.{config.NascentSoul.MinPlayerLevel} 开启元婴");
        return (p, null);
    }

    private void ResetExploreDaily(Infrastructure.Data.Entities.PlayerEntity p, NascentState s)
    {
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        if (p.ExploreDailyDate != today)
        {
            p.ExploreDailyDate = today;
            p.ExploreCountToday = 0;
            s.ExploresToday = 0;
        }
        else
            s.ExploresToday = p.ExploreCountToday;
    }

    private static NascentState Parse(Infrastructure.Data.Entities.PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.NascentSoulJson))
            return new NascentState { DivinePower = 100 };
        try { return JsonSerializer.Deserialize<NascentState>(p.NascentSoulJson, JsonOpts) ?? new(); }
        catch { return new NascentState { DivinePower = 100 }; }
    }

    private static void Save(Infrastructure.Data.Entities.PlayerEntity p, NascentState s)
    {
        p.NascentSoulJson = JsonSerializer.Serialize(s, JsonOpts);
        p.ExploreCountToday = s.ExploresToday;
        p.ExploreDailyDate = DateTime.UtcNow.ToString("yyyy-MM-dd");
    }

    private static List<string> ParseXianYuan(string json)
    {
        try { return JsonSerializer.Deserialize<List<string>>(json) ?? []; }
        catch { return []; }
    }

    private sealed class NascentState
    {
        public int Level { get; set; } = 1;
        public int RealmTier { get; set; } = 1;
        public int DivinePower { get; set; } = 100;
        public int ExploresToday { get; set; }
    }
}
