using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.NascentSoul;
using Xiuxian.Game.Abstractions.RunRing;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.NascentSoul;

public sealed class NascentSoulService(
    XiuxianDbContext db,
    GameConfigStore config,
    IRunRingService runRing,
    NascentRelicMatchStore relicStore) : INascentSoulService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public async Task<string> ShowNascentSoulAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return NascentSoulTexts.NeedRegister;
        if (p.Level < config.NascentSoul.MinPlayerLevel) return NascentSoulTexts.LevelGate;
        var s = Parse(p);
        ResetExploreDaily(p, s);
        var stats = NascentSoulCalculator.Compute(s, BuildXianYuan(p));
        var tierName = config.NascentSoul.RealmTiers.FirstOrDefault(t => t.Tier == s.RealmTier)?.Name ?? "未凝练";
        var yuanLiPct = NascentSoulCalculator.YuanLiRequiredForLevel(s.Level + 1, config.NascentSoul.LevelUpYuanLi);
        var pct = yuanLiPct > 0 ? s.YuanLi * 100.0 / yuanLiPct : 0;
        var aptLines = stats.AptitudeByElement.Select(kv => $"🪬{kv.Key}系资质加成:{kv.Value}");
        return $"""
            =====🧙我的元婴🧙=====
            📶元婴等级:{s.Level}
            ☯元力值:{s.YuanLi}({pct:F1}%)
            🗯探索次数:{s.ExploresToday}/{config.NascentSoul.DailyExploreLimit}
            👶元婴境界:{(s.RealmTier > 0 ? tierName : "未凝练")}
            🩸生命:{stats.Life}
            🗡攻击:{stats.Attack}
            🛡防御:{stats.Defense}
            🔍神识:{stats.DivineSense}
            🧿灵力值增加上限:{s.BonusSpiritCap}
            ⏫︎灵力回复增加:{s.BonusSpiritRegenPer6s}/每6秒
            {string.Join("\n", aptLines)}
            ================
            🧫灵髓数量:{s.SpiritMarrow}
            【探索#地图编号】【一键探索#编号】
            【元婴升级】【元婴境界】【仙缘】【鉴定仙缘】
            """;
    }

    public async Task<string> ShowRealmAsync(string wxId, int page, CancellationToken ct = default)
    {
        var p = await RequireNascent(wxId, ct);
        if (p.player is null) return p.error!;
        var s = Parse(p.player);
        if (s.RealmTier <= 0) return NascentSoulTexts.NeedRefineFirst;
        var inv = InventoryHelper.Parse(p.player.InventoryJson);
        var fluid = InventoryHelper.Get(inv, config.NascentSoul.Items.InnateFluid);
        var ding = InventoryHelper.Get(inv, config.NascentSoul.Items.DinglingCharm);
        var tiers = s.Tiers.OrderBy(t => t.Tier).ToList();
        var slice = page <= 1 ? tiers.Take(4) : tiers.Skip(4).Take(3);
        var lines = slice.Select(FormatTierBlock);
        var footer = page <= 1 && s.RealmTier > 4
            ? "【元婴境界#2】查看后三重境界"
            : "";
        return $"""
            =====🧙元婴境界🧙=====
            {string.Join("\n----------------------\n", lines)}
            ================
            🧴先天灵液:{fluid}
            📜元婴定灵符:{ding}
            ================
            {footer}
            【元婴凝练】提升元婴境界
            【元婴重凝#境界】重新凝练（一重/二重…）
            【定灵重凝#境界#属性】锁定重凝，最多2项
            """;
    }

    public async Task<(bool Ok, string Reply)> LevelUpNascentAsync(string wxId, CancellationToken ct = default)
    {
        var p = await RequireNascent(wxId, ct);
        if (p.player is null) return (false, p.error!);
        var s = Parse(p.player);
        if (s.RealmTier <= 0) return (false, NascentSoulTexts.NeedRefineFirst);
        if (s.Level >= config.NascentSoul.MaxNascentLevel) return (false, "❌已达元婴等级上限");
        var needYuan = NascentSoulCalculator.YuanLiRequiredForLevel(s.Level + 1, config.NascentSoul.LevelUpYuanLi);
        if (s.YuanLi < needYuan)
            return (false, $"❌元力不足,无法升级,本次还需要元力值{needYuan - s.YuanLi}");
        var needMarrow = NascentSoulCalculator.SpiritMarrowCostForLevel(s.Level, config.NascentSoul.SpiritMarrowCost);
        if (s.SpiritMarrow < needMarrow)
            return (false, $"❌灵髓不足,无法升级,本次需要{needMarrow}个灵髓");
        var before = NascentSoulCalculator.Compute(s, BuildXianYuan(p.player));
        s.SpiritMarrow -= needMarrow;
        s.YuanLi -= needYuan;
        s.Level++;
        var delta = NascentSoulCalculator.SumTierStats(s.Tiers);
        Save(p.player, s);
        await db.SaveChangesAsync(ct);
        var after = NascentSoulCalculator.Compute(s, BuildXianYuan(p.player));
        return (true, $"""
            ⏫元婴等级提升{s.Level - 1}👉{s.Level}
            🧠神识{before.DivineSense}👉{after.DivineSense}
            🩸生命{before.Life}👉{after.Life}
            🗡攻击{before.Attack}👉{after.Attack}
            🛡防御{before.Defense}👉{after.Defense}
            """);
    }

    public async Task<(bool Ok, string Reply)> RefineRealmAsync(string wxId, CancellationToken ct = default)
    {
        var p = await RequireNascent(wxId, ct);
        if (p.player is null) return (false, p.error!);
        var s = Parse(p.player);
        var nextTier = s.RealmTier + 1;
        var tier = config.NascentSoul.RealmTiers.FirstOrDefault(t => t.Tier == nextTier);
        if (tier is null) return (false, "已达最高元婴境界");
        var inv = InventoryHelper.Parse(p.player.InventoryJson);
        var pills = config.NascentSoul.Items.HuayingPill;
        var fluid = config.NascentSoul.Items.InnateFluid;
        if (InventoryHelper.Get(inv, pills) < tier.Pills)
            return (false, $"❌化婴丹不足，需要×{tier.Pills}");
        if (InventoryHelper.Get(inv, fluid) < tier.InnateFluid)
            return (false, $"❌先天灵液不足，需要×{tier.InnateFluid}");
        InventoryHelper.Add(inv, pills, -tier.Pills);
        InventoryHelper.Add(inv, fluid, -tier.InnateFluid);
        InventoryHelper.Save(p.player, inv);
        var roll = NascentSoulCalculator.RollTier(tier, config.NascentSoul, Random.Shared);
        s.Tiers.RemoveAll(t => t.Tier == tier.Tier);
        s.Tiers.Add(roll);
        s.RealmTier = tier.Tier;
        Save(p.player, s);
        await db.SaveChangesAsync(ct);
        return (true, FormatRefineSuccess(tier, roll));
    }

    public async Task<(bool Ok, string Reply)> RerefineRealmAsync(string wxId, int tierNum, CancellationToken ct = default)
    {
        var p = await RequireNascent(wxId, ct);
        if (p.player is null) return (false, p.error!);
        if (tierNum < 1 || tierNum > 7) return (false, "❌境界无效");
        var s = Parse(p.player);
        if (tierNum > s.RealmTier) return (false, "❌尚未凝练该重境界");
        var tier = config.NascentSoul.RealmTiers.First(t => t.Tier == tierNum);
        var inv = InventoryHelper.Parse(p.player.InventoryJson);
        var fluid = config.NascentSoul.Items.InnateFluid;
        if (InventoryHelper.Get(inv, fluid) < tier.InnateFluid)
            return (false, $"❌先天灵液不足，需要×{tier.InnateFluid}");
        InventoryHelper.Add(inv, fluid, -tier.InnateFluid);
        InventoryHelper.Save(p.player, inv);
        var roll = NascentSoulCalculator.RollTier(tier, config.NascentSoul, Random.Shared);
        s.Tiers.RemoveAll(t => t.Tier == tierNum);
        s.Tiers.Add(roll);
        Save(p.player, s);
        await db.SaveChangesAsync(ct);
        return (true, $"🆗重凝【{tier.Name}】成功\n{FormatTierStats(roll, tier)}");
    }

    public async Task<(bool Ok, string Reply)> DinglingRerefineAsync(string wxId, int tierNum, IReadOnlyList<string> lockKeys, CancellationToken ct = default)
    {
        var p = await RequireNascent(wxId, ct);
        if (p.player is null) return (false, p.error!);
        if (tierNum < 1 || tierNum > 7) return (false, "❌境界无效");
        var locks = lockKeys.Where(k => !string.IsNullOrWhiteSpace(k)).Take(2).ToList();
        var s = Parse(p.player);
        if (tierNum > s.RealmTier) return (false, "❌尚未凝练该重境界");
        var tier = config.NascentSoul.RealmTiers.First(t => t.Tier == tierNum);
        var prev = s.Tiers.FirstOrDefault(t => t.Tier == tierNum);
        var inv = InventoryHelper.Parse(p.player.InventoryJson);
        var fluid = config.NascentSoul.Items.InnateFluid;
        var ding = config.NascentSoul.Items.DinglingCharm;
        var dingCost = locks.Count switch { 0 => 0, 1 => config.NascentSoul.DinglingCostOneLock, 2 => config.NascentSoul.DinglingCostTwoLock, _ => config.NascentSoul.DinglingCostTwoLock };
        if (InventoryHelper.Get(inv, fluid) < tier.InnateFluid)
            return (false, $"❌先天灵液不足，需要×{tier.InnateFluid}");
        if (dingCost > 0 && InventoryHelper.Get(inv, ding) < dingCost)
            return (false, locks.Count >= 2 ? $"❌本次还需要元婴定灵符{dingCost}个" : "❌元婴定灵符不足");
        InventoryHelper.Add(inv, fluid, -tier.InnateFluid);
        if (dingCost > 0) InventoryHelper.Add(inv, ding, -dingCost);
        InventoryHelper.Save(p.player, inv);
        var roll = NascentSoulCalculator.RollTier(tier, config.NascentSoul, Random.Shared);
        NascentSoulCalculator.ApplyLocks(roll, prev, locks);
        var lines = FormatDinglingDiff(prev, roll, tier, locks);
        s.Tiers.RemoveAll(t => t.Tier == tierNum);
        s.Tiers.Add(roll);
        Save(p.player, s);
        await db.SaveChangesAsync(ct);
        var remainFluid = InventoryHelper.Get(inv, fluid);
        var remainDing = InventoryHelper.Get(inv, ding);
        return (true, $"""
            🆗重凝道纹成功
            {lines}
            🧴消耗先天灵液:{tier.InnateFluid}
            🧴剩余先天灵液:{remainFluid}
            📜消耗元婴定灵符:{dingCost}
            📜剩余元婴定灵符:{remainDing}
            """);
    }

    public async Task<(bool Ok, string Reply)> ExploreAsync(string wxId, int mapId, CancellationToken ct = default)
    {
        var p = await RequireNascent(wxId, ct);
        if (p.player is null) return (false, p.error!);
        var s = Parse(p.player);
        if (s.PendingExplore is not null) return (false, "❌请先处理当前探索机遇（发送【机遇1】等）");
        if (s.RelicPending is { Claimed: false }) return (false, NascentSoulTexts.RelicBlocksExplore);
        if (s.RegisteredRelicRoomId is not null) return (false, NascentSoulTexts.RelicBlocksExplore);
        ResetExploreDaily(p.player, s);
        if (s.ExploresToday >= config.NascentSoul.DailyExploreLimit) return (false, NascentSoulTexts.ExploreLimit);
        var map = config.NascentExplore.Maps.FirstOrDefault(m => m.Id == mapId);
        if (map is null) return (false, "❌探索地图不存在");
        var stats = NascentSoulCalculator.Compute(s, BuildXianYuan(p.player));
        if (stats.DivineSense < map.RequiredDivineSense)
            return (false, $"❌神识不足,进入【{map.Name}】探索需要达到{map.RequiredDivineSense}神识");
        s.ExploresToday++;
        var progressKey = mapId.ToString();
        var prog = s.MapProgress.GetValueOrDefault(progressKey);
        var delta = Random.Shared.Next(config.NascentExplore.ProgressPerExplore[0], config.NascentExplore.ProgressPerExplore[^1] + 1);
        prog = Math.Min(100, prog + delta);
        s.MapProgress[progressKey] = prog;
        var yuan = config.NascentExplore.YuanLiBaseByMap + mapId * config.NascentExplore.YuanLiPerMap;
        s.YuanLi += yuan;
        var inv = InventoryHelper.Parse(p.player.InventoryJson);
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"🔍元婴分身在{map.Name}游历时……");
        sb.AppendLine($"☯获得元力值:{yuan}");
        sb.AppendLine($"🗺当前探索度{prog}%");
        if (Random.Shared.Next(1000) < config.NascentExplore.SpiritMarrowEventChancePermille)
        {
            var tier = config.NascentExplore.SpiritMarrowByMapTier.First(t => mapId >= t.MapFrom && mapId <= t.MapTo);
            var n = Random.Shared.Next(tier.Min, tier.Max + 1);
            s.SpiritMarrow += n;
            sb.AppendLine($"🎁获得灵髓×{n}");
        }
        if (Random.Shared.Next(1000) < 150)
        {
            InventoryHelper.Add(inv, config.XianYuan.UnidentifiedItem, 1);
            sb.AppendLine("🎁获得未鉴定的仙缘×1");
        }
        TrySpecialEvent(s, map, sb);
        if (Random.Shared.Next(1000) < RelicSpawnChance(mapId))
        {
            var roomId = relicStore.CreateRoom(mapId, mapId);
            sb.AppendLine($"🔍发现一处大型秘境 🆔{roomId}");
            sb.AppendLine("🕐︎当报名人数达8名或15分钟后将开启秘境");
            sb.AppendLine("【秘境】查看列表 · 【报名秘境#编号】");
        }
        else if (Random.Shared.Next(100) < 35)
        {
            s.PendingExplore = BuildMerchantEvent(map, yuan);
            sb.AppendLine(s.PendingExplore.Narrative);
            sb.AppendLine("=====================");
            for (var i = 0; i < s.PendingExplore.Choices.Count; i++)
                sb.AppendLine($"【机遇{i + 1}】{s.PendingExplore.Choices[i].Label}");
        }
        else
        {
            var cult = Random.Shared.Next(1500, 4500);
            p.player.Cultivation += cult;
            sb.AppendLine($"🎁获得修为{cult}");
        }
        InventoryHelper.Save(p.player, inv);
        Save(p.player, s);
        p.player.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        await runRing.RecordExploreAsync(wxId, ct);
        return (true, sb.ToString().TrimEnd());
    }

    public async Task<(bool Ok, string Reply)> ResolveExploreChoiceAsync(string wxId, int choiceIndex, CancellationToken ct = default)
    {
        var p = await RequireNascent(wxId, ct);
        if (p.player is null) return (false, p.error!);
        var s = Parse(p.player);
        var pending = s.PendingExplore;
        if (pending is null) return (false, "❌当前没有待处理的探索机遇");
        if (choiceIndex < 1 || choiceIndex > pending.Choices.Count) return (false, "❌机遇选项无效");
        var choice = pending.Choices[choiceIndex - 1];
        s.PendingExplore = null;
        var inv = InventoryHelper.Parse(p.player.InventoryJson);
        var sb = new System.Text.StringBuilder();
        switch (choice.OutcomeKey)
        {
            case "buy":
                var price = Random.Shared.Next(50_000, 300_000);
                if (p.player.SpiritStones < price)
                {
                    sb.AppendLine("❌灵石不足，无法购买");
                    break;
                }
                p.player.SpiritStones -= price;
                InventoryHelper.Add(inv, config.XianYuan.UnidentifiedItem, 1);
                sb.AppendLine($"💬花费了{price}灵石购买了未鉴定的仙缘");
                sb.AppendLine("🎁获得了未鉴定的仙缘×1");
                break;
            case "leave":
                sb.AppendLine("💬转身离去。");
                break;
            case "rob":
                if (Random.Shared.Next(2) == 0)
                {
                    var bonus = pending.YuanLiReward / 2;
                    s.YuanLi += bonus;
                    sb.AppendLine("💬趁其不备夺取成功");
                    sb.AppendLine($"☯获得元力值:{bonus}");
                }
                else
                {
                    sb.AppendLine("💬对方早有防范，只得离去");
                    s.YuanLi += pending.YuanLiReward;
                    sb.AppendLine($"☯获得元力值:{pending.YuanLiReward}");
                }
                break;
        }
        InventoryHelper.Save(p.player, inv);
        Save(p.player, s);
        await db.SaveChangesAsync(ct);
        return (true, sb.ToString().TrimEnd());
    }

    public async Task<(bool Ok, string Reply)> BatchExploreAsync(string wxId, int mapId, CancellationToken ct = default)
    {
        var p = await RequireNascent(wxId, ct);
        if (p.player is null) return (false, p.error!);
        var s = Parse(p.player);
        var key = mapId.ToString();
        if (s.MapProgress.GetValueOrDefault(key) < 100)
            return (false, "❌探索度未满100%，无法一键探索");
        if (p.player.Level < 91) return (false, "❌等级不足");
        return await ExploreAsync(wxId, mapId, ct);
    }

    public async Task<string> ShowRelicListAsync(string wxId, int? levelFilter, CancellationToken ct = default)
    {
        _ = wxId;
        var rooms = relicStore.ListOpen(levelFilter);
        if (rooms.Count == 0) return "=====🧙遗迹列表🧙=====\n暂无开放秘境\n【探索#地图编号】可发现秘境";
        var blocks = rooms.Select(r =>
            $"""
            🆔秘境编号:{r.Id}
            🔢秘境等级:Lv{r.MapLevel}
            🚶秘境内人数:{r.Players.Count}/8
            🕐︎最迟开启时间:{r.OpenAt.LocalDateTime:HH:mm}
            """);
        return $"=====🧙遗迹列表🧙=====\n{string.Join("----------------------\n", blocks)}\n===============\n【报名秘境#编号】";
    }

    public async Task<(bool Ok, string Reply)> SignupRelicAsync(string wxId, long roomId, CancellationToken ct = default)
    {
        var p = await RequireNascent(wxId, ct);
        if (p.player is null) return (false, p.error!);
        var room = relicStore.Get(roomId);
        if (room is null) return (false, "❌秘境不存在");
        var name = p.player.NickName ?? wxId;
        if (!relicStore.TrySignup(room, wxId, name))
            return (false, "❌报名失败或已满");
        var s = Parse(p.player);
        s.RegisteredRelicRoomId = roomId;
        Save(p.player, s);
        if (room.Players.Count >= config.NascentSoul.Relic.MaxPlayers)
            await ResolveRelicRoomAsync(room, ct);
        await db.SaveChangesAsync(ct);
        return (true, $"🆗报名成功,当前人数{room.Players.Count}/8\n🕐︎秘境开启时间{room.OpenAt.LocalDateTime:HH:mm}或满人后开启\n❗报名秘境后,直到结束前不能探索");
    }

    public async Task<(bool Ok, string Reply)> ClaimRelicAsync(string wxId, CancellationToken ct = default)
    {
        var p = await RequireNascent(wxId, ct);
        if (p.player is null) return (false, p.error!);
        var s = Parse(p.player);
        if (s.RelicPending is null || s.RelicPending.Claimed)
            return (false, "❌没有可领取的秘境奖励");
        s.RelicPending.Claimed = true;
        s.RegisteredRelicRoomId = null;
        var rank = s.RelicPending.Rank;
        var lv = s.RelicPending.MapLevel;
        var marrow = rank switch { 1 => Math.Max(4, lv / 7), 2 => Math.Max(2, lv / 14), _ => 1 };
        var stones = rank switch { 1 => 5000L * Math.Max(1, lv / 5), 2 => 2000L * Math.Max(1, lv / 5), _ => 1000L };
        var yuan = rank switch { 1 => 25L * lv, 2 => 13L * lv, _ => 10L * lv };
        if (lv >= 10 && rank <= 2)
        {
            var inv = InventoryHelper.Parse(p.player.InventoryJson);
            InventoryHelper.Add(inv, config.XianYuan.UnidentifiedItem, rank == 1 ? 3 : 1);
            InventoryHelper.Save(p.player, inv);
        }
        s.SpiritMarrow += marrow;
        s.YuanLi += yuan;
        p.player.SpiritStones += stones;
        Save(p.player, s);
        await db.SaveChangesAsync(ct);
        var title = rank switch { 1 => "第一名", 2 => "第二名", _ => "未进前二名" };
        return (true, $"""
            🥳恭喜,上次秘境斩获{title}
            🎁获得元力值×{yuan}
            🎁获得灵髓×{marrow}
            🎁获得灵石×{stones}
            """);
    }

    public async Task<(bool Ok, string Reply)> DisturbAsync(string wxId, string? targetWxId, CancellationToken ct = default)
    {
        var p = await RequireNascent(wxId, ct);
        if (p.player is null) return (false, p.error!);
        var s = Parse(p.player);
        if (s.RealmTier <= 0) return (false, NascentSoulTexts.NeedRefineFirst);
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (s.DisturbCooldownUntilUnix > now)
        {
            var left = s.DisturbCooldownUntilUnix - now;
            return (false, $"❌神识干扰正在CD中\n🕐︎剩余:{left}秒");
        }
        s.DisturbCooldownUntilUnix = now + config.NascentSoul.Disturb.CooldownSeconds;
        await runRing.RecordDisturbAsync(wxId, targetWxId, ct);
        if (string.IsNullOrWhiteSpace(targetWxId))
        {
            Save(p.player, s);
            await db.SaveChangesAsync(ct);
            return (true, "🥳神识干扰已施展（跑环任务可计数）");
        }
        var target = await db.Players.FirstOrDefaultAsync(x => x.WxId == targetWxId, ct);
        if (target is null)
        {
            Save(p.player, s);
            await db.SaveChangesAsync(ct);
            return (true, "🥳神识干扰已施展");
        }
        if (Random.Shared.Next(1000) < config.NascentSoul.Disturb.FailChancePermille)
        {
            Save(p.player, s);
            await db.SaveChangesAsync(ct);
            return (true, $"😞神识干扰【{target.NickName ?? targetWxId}】失败,自身心神不宁");
        }
        if (Random.Shared.Next(1000) < config.NascentSoul.Disturb.StealSpiritStonesChancePermille)
        {
            var amt = Random.Shared.Next(config.NascentSoul.Disturb.StealMin, config.NascentSoul.Disturb.StealMax + 1);
            amt = (int)Math.Min(amt, target.SpiritStones);
            target.SpiritStones -= amt;
            p.player.SpiritStones += amt;
            target.UpdatedAt = DateTimeOffset.UtcNow;
            Save(p.player, s);
            await db.SaveChangesAsync(ct);
            return (true, $"🥳趁【{target.NickName ?? targetWxId}】神识被干扰时,偷取了对方{amt}灵石");
        }
        Save(p.player, s);
        await db.SaveChangesAsync(ct);
        return (true, $"🥳神识干扰【{target.NickName ?? targetWxId}】成功");
    }

    public async Task<string> ShowXianYuanAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return NascentSoulTexts.NeedRegister;
        var bag = ParseXianYuanBag(p);
        bag.Unidentified = InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), config.XianYuan.UnidentifiedItem);
        var coll = BuildXianYuan(p);
        var stats = NascentSoulCalculator.Compute(Parse(p), coll);
        var lifeLines = config.XianYuan.Entries.Where(e => e.Category == "life").Select(e => $"⚙{e.Name}:🩸{bag.Counts.GetValueOrDefault(e.Id)}");
        var atkLines = config.XianYuan.Entries.Where(e => e.Category == "attack").Select(e => $"⚙{e.Name}:🗡{bag.Counts.GetValueOrDefault(e.Id)}");
        var defLines = config.XianYuan.Entries.Where(e => e.Category == "defense").Select(e => $"⚙{e.Name}:🛡{bag.Counts.GetValueOrDefault(e.Id)}");
        var senseLines = config.XianYuan.Entries.Where(e => e.Category == "sense").Select(e => $"⚙{e.Name}:🔍{bag.Counts.GetValueOrDefault(e.Id)}");
        return $"""
            =====🧙我的仙缘🧙=====
            ⚙未鉴定的仙缘:{bag.Unidentified}
            🩸元婴生命:{stats.Life} 🗡元婴攻击:{stats.Attack}
            🛡元婴防御:{stats.Defense} 🔍元婴神识:{stats.DivineSense}
            🗡仙缘收集总等级:{coll.TotalLevel}
            🩸元婴生命加成:{coll.LifePct:F1}%
            🗡元婴攻击加成:{coll.AttackPct:F1}%
            🛡元婴防御加成:{coll.DefensePct:F1}%
            🔍元婴神识加成:{coll.SensePct:F1}%
            ----------------------
            {string.Join("\n", lifeLines)}
            ----------------------
            {string.Join("\n", atkLines)}
            ----------------------
            {string.Join("\n", defLines)}
            ----------------------
            {string.Join("\n", senseLines)}
            =====================
            【鉴定仙缘】【鉴定仙缘#数量】【一键鉴定仙缘】
            """;
    }

    public async Task<(bool Ok, string Reply)> IdentifyXianYuanAsync(string wxId, int count, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, NascentSoulTexts.NeedRegister);
        var s = Parse(p);
        var stats = NascentSoulCalculator.Compute(s, BuildXianYuan(p));
        if (stats.DivineSense < config.XianYuan.IdentifyDivineSenseMin)
            return (false, $"❌神识不足{config.XianYuan.IdentifyDivineSenseMin}，无法鉴定仙缘");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var key = config.XianYuan.UnidentifiedItem;
        var have = InventoryHelper.Get(inv, key);
        if (have <= 0) return (false, "❌没有未鉴定的仙缘");
        if (count <= 0) count = have;
        count = Math.Min(count, have);
        InventoryHelper.Add(inv, key, -count);
        InventoryHelper.Save(p, inv);
        var bag = ParseXianYuanBag(p);
        var pool = config.XianYuan.Entries;
        var gained = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < count; i++)
        {
            var pick = pool[Random.Shared.Next(pool.Count)];
            if (pick.Stat == "sense" && Random.Shared.Next(1000) >= config.XianYuan.SenseLocationChancePermille)
            {
                var nonSense = pool.Where(e => e.Stat != "sense").ToList();
                if (nonSense.Count > 0) pick = nonSense[Random.Shared.Next(nonSense.Count)];
            }
            gained[pick.Name] = gained.GetValueOrDefault(pick.Name) + 1;
            bag.Counts[pick.Id] = bag.Counts.GetValueOrDefault(pick.Id) + 1;
        }
        SaveXianYuanBag(p, bag);
        await db.SaveChangesAsync(ct);
        var lines = gained.Select(kv => $"🎁获得奇珍【{kv.Key}】×{kv.Value}");
        return (true, $"🆗成功鉴定{count}个仙缘\n{string.Join("\n", lines)}");
    }

    private async Task ResolveRelicRoomAsync(NascentRelicRoom room, CancellationToken ct)
    {
        var fighters = new List<(string WxId, int Atk, int Def, int Hp)>();
        foreach (var pl in room.Players)
        {
            var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == pl.WxId, ct);
            if (p is null) continue;
            var st = NascentSoulCalculator.Compute(Parse(p), BuildXianYuan(p));
            fighters.Add((pl.WxId, st.Attack, st.Defense, st.Life));
        }
        var order = fighters.OrderByDescending(f => f.Atk + f.Def / 2).ToList();
        for (var i = 0; i < order.Count; i++)
        {
            var rank = i < 2 ? i + 1 : 3;
            var wx = order[i].WxId;
            var player = await db.Players.FirstOrDefaultAsync(x => x.WxId == wx, ct);
            if (player is null) continue;
            var s = Parse(player);
            s.RelicPending = new NascentRelicPendingReward { MapLevel = room.MapLevel, Rank = rank };
            s.RegisteredRelicRoomId = null;
            Save(player, s);
        }
        relicStore.FinishRoom(room);
    }

    private int RelicSpawnChance(int mapId) =>
        mapId >= 26 ? config.NascentSoul.Relic.SpawnChanceLast3MapsPermille : config.NascentSoul.Relic.SpawnChancePermille;

    private void TrySpecialEvent(NascentSoulState s, NascentExploreMapDef map, System.Text.StringBuilder sb)
    {
        var key = map.Id.ToString();
        var pityCfg = config.NascentExplore.SpecialEventPity.First(p => map.Id >= p.MapFrom && map.Id <= p.MapTo);
        s.ExplorePityCounter.TryGetValue(key, out var pity);
        pity++;
        var trigger = pity >= pityCfg.Pity || Random.Shared.Next(1000) < pityCfg.ChancePermille;
        if (!trigger) { s.ExplorePityCounter[key] = pity; return; }
        s.ExplorePityCounter[key] = 0;
        s.MapSpecialEvents.TryGetValue(key, out var cnt);
        cnt++;
        s.MapSpecialEvents[key] = cnt;
        sb.AppendLine("✨触发特殊事件「天道感悟」");
        sb.AppendLine($"🔍神识提升{Random.Shared.Next(8, 30)}");
        if (cnt >= 2) s.BonusSpiritCap += 100;
        if (cnt >= 3) s.BonusSpiritRegenPer6s += Random.Shared.Next(6, 9);
    }

    private static NascentExplorePending BuildMerchantEvent(NascentExploreMapDef map, int yuan) => new()
    {
        MapId = map.Id,
        MapName = map.Name,
        YuanLiReward = yuan,
        Narrative = $"🔍元婴分身在{map.Name}游历时，碰到了云游商人……",
        Choices =
        [
            new() { Label = "购买物品", OutcomeKey = "buy" },
            new() { Label = "离去", OutcomeKey = "leave" },
            new() { Label = "趁机夺取", OutcomeKey = "rob" },
        ],
    };

    private static string FormatRefineSuccess(NascentRealmTier tier, NascentTierRoll roll) =>
        $"""
        🆗凝练境界【{tier.Name}】成功
        💊消耗化婴丹:{tier.Pills}个
        {FormatTierStats(roll, tier)}
        """;

    private static string FormatTierStats(NascentTierRoll roll, NascentRealmTier tier)
    {
        var lines = new List<string>
        {
            $"🪬{roll.AptitudeElement}系资质+{roll.Aptitude} ({tier.CapAptitude})",
            $"🔍神识成长+{roll.DivineSense} ({tier.CapDivineSense})",
            $"🩸生命成长+{roll.Life} ({tier.CapLife})",
            $"🗡攻击成长+{roll.Attack} ({tier.CapAttack})",
            $"🛡防御成长+{roll.Defense} ({tier.CapDefense})",
        };
        foreach (var sp in roll.Specials)
            lines.Add($"✨特殊:元婴{sp.Kind}+{sp.Percent}%");
        return string.Join("\n", lines);
    }

    private static string FormatTierBlock(NascentTierRoll roll)
    {
        var tier = roll.Tier;
        var name = roll.Tier switch
        {
            1 => "一重·凝丝", 2 => "二重·分念", 3 => "三重·照微", 4 => "四重·雷音",
            5 => "五重·摄物", 6 => "六重·化道", 7 => "七重·法相", _ => $"{tier}重",
        };
        var sp = string.Join("\n", roll.Specials.Select(s => $"✨特殊:元婴{s.Kind}+{s.Percent}%"));
        return $"""
            👶{name} 🪬{roll.AptitudeElement}系资质:{roll.Aptitude}
            🔍神识:{roll.DivineSense}  🩸生命:{roll.Life}
            🗡攻击:{roll.Attack}  🛡防御:{roll.Defense}
            {sp}
            """;
    }

    private static string FormatDinglingDiff(NascentTierRoll? prev, NascentTierRoll roll, NascentRealmTier tier, IReadOnlyList<string> locks)
    {
        string F(string name, double a, double b, string cap, bool locked) =>
            $"{name}:{a}👉{b}{(locked ? "🔒" : "")} ({cap})";
        var aptLock = locks.Contains("资质");
        var lines = new List<string>
        {
            $"🪬{roll.AptitudeElement}系资质{(prev is null ? roll.Aptitude : prev.Aptitude)}👉{roll.Aptitude}{(aptLock ? "🔒" : "")} ({tier.CapAptitude})",
            F("🧠神识成长", prev?.DivineSense ?? 0, roll.DivineSense, tier.CapDivineSense.ToString(), locks.Contains("神识")),
            F("🩸生命成长", prev?.Life ?? 0, roll.Life, tier.CapLife.ToString(), locks.Contains("生命")),
            F("🗡攻击成长", prev?.Attack ?? 0, roll.Attack, tier.CapAttack.ToString(), locks.Contains("攻击")),
            F("🛡防御成长", prev?.Defense ?? 0, roll.Defense, tier.CapDefense.ToString(), locks.Contains("防御")),
        };
        if (prev is not null)
            for (var i = 0; i < Math.Max(prev.Specials.Count, roll.Specials.Count); i++)
            {
                var a = i < prev.Specials.Count ? $"✨特殊:{prev.Specials[i].Kind}+{prev.Specials[i].Percent}%" : "";
                var b = i < roll.Specials.Count ? $"✨特殊:{roll.Specials[i].Kind}+{roll.Specials[i].Percent}%" : "";
                if (!string.IsNullOrEmpty(a) || !string.IsNullOrEmpty(b))
                    lines.Add($"{a} 👉 {b}".Trim());
            }
        return string.Join("\n", lines);
    }

    private XianYuanCollection BuildXianYuan(PlayerEntity p)
    {
        var bag = ParseXianYuanBag(p);
        var tier = config.XianYuan.CollectionTiers.First(t => bag.TotalCollectionLevel <= t.MaxTotalLevel);
        int LifeFlat = 0, AtkFlat = 0, DefFlat = 0, SenseFlat = 0;
        double lifePct = 0, atkPct = 0, defPct = 0, sensePct = 0;
        foreach (var e in config.XianYuan.Entries)
        {
            var c = bag.Counts.GetValueOrDefault(e.Id);
            var sets = c / tier.PerCount;
            if (sets <= 0) continue;
            switch (e.Stat)
            {
                case "life": LifeFlat += sets * tier.LifeFlat; lifePct += sets * 0.1; break;
                case "attack": AtkFlat += sets * tier.AttackFlat; atkPct += sets * 0.1; break;
                case "defense": DefFlat += sets * tier.DefenseFlat; defPct += sets * 0.1; break;
                case "sense": SenseFlat += sets * tier.SenseFlat; sensePct += sets * 0.1; break;
            }
        }
        return new XianYuanCollection
        {
            Counts = bag.Counts,
            TotalLevel = bag.TotalCollectionLevel,
            LifeFlat = LifeFlat,
            AttackFlat = AtkFlat,
            DefenseFlat = DefFlat,
            SenseFlat = SenseFlat,
            LifePct = lifePct,
            AttackPct = atkPct,
            DefensePct = defPct,
            SensePct = sensePct,
        };
    }

    private sealed class XianYuanBagState
    {
        public int Unidentified { get; set; }
        public Dictionary<string, int> Counts { get; set; } = new(StringComparer.Ordinal);
        public int TotalCollectionLevel => Counts.Values.Sum();
    }

    private static XianYuanBagState ParseXianYuanBag(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.XianYuanJson)) return new();
        try
        {
            var doc = JsonSerializer.Deserialize<XianYuanBagState>(p.XianYuanJson, JsonOpts);
            return doc ?? new();
        }
        catch
        {
            try
            {
                var list = JsonSerializer.Deserialize<List<string>>(p.XianYuanJson, JsonOpts) ?? [];
                var bag = new XianYuanBagState();
                foreach (var id in list) bag.Counts[id] = bag.Counts.GetValueOrDefault(id) + 1;
                return bag;
            }
            catch { return new(); }
        }
    }

    private static void SaveXianYuanBag(PlayerEntity p, XianYuanBagState bag) =>
        p.XianYuanJson = JsonSerializer.Serialize(bag, JsonOpts);

    private async Task<(PlayerEntity? player, string? error)> RequireNascent(string wxId, CancellationToken ct)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (null, NascentSoulTexts.NeedRegister);
        if (p.Level < config.NascentSoul.MinPlayerLevel) return (null, NascentSoulTexts.LevelGate);
        return (p, null);
    }

    private void ResetExploreDaily(PlayerEntity p, NascentSoulState s)
    {
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        if (p.ExploreDailyDate != today)
        {
            p.ExploreDailyDate = today;
            p.ExploreCountToday = 0;
            s.ExploresToday = 0;
        }
        else s.ExploresToday = p.ExploreCountToday;
    }

    private static NascentSoulState Parse(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.NascentSoulJson))
            return new NascentSoulState();
        try { return JsonSerializer.Deserialize<NascentSoulState>(p.NascentSoulJson, JsonOpts) ?? new(); }
        catch
        {
            return new NascentSoulState();
        }
    }

    private static void Save(PlayerEntity p, NascentSoulState s)
    {
        p.NascentSoulJson = JsonSerializer.Serialize(s, JsonOpts);
        p.ExploreCountToday = s.ExploresToday;
        p.ExploreDailyDate = DateTime.UtcNow.ToString("yyyy-MM-dd");
    }
}
