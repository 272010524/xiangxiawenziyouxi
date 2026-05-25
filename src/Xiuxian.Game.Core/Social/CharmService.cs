using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Social;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Social;

public sealed class CharmService(XiuxianDbContext db, GameConfigStore config) : ICharmService
{
    public async Task<string> ShowMyCharmAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var flags = PlayerFlagsHelper.Load(p);
        EnsureWeek(flags);
        var bonus = await GetCultivationBonusPercentAsync(wxId, cancellationToken);
        var master = flags.XianNuMasterWxId;
        return $"""
            =====🌸魅力🌸=====
            魅力值：{flags.CharmValue}
            本周送花：{flags.CharmWeekFlowers}
            修炼加成：{bonus}%
            {(master is null ? "" : $"契主：{master} 身价{flags.XianNuContractPrice}灵晶\n")}
            【赠送鲜花#UID#数量】【魅力榜】【我的魅力】
            """;
    }

    public async Task<string> ShowLeaderboardAsync(CancellationToken cancellationToken = default)
    {
        var week = GetWeekKey();
        var players = await db.Players.AsNoTracking().ToListAsync(cancellationToken);
        var ranked = players
            .Select(p => (P: p, F: PlayerFlagsHelper.Load(p)))
            .Where(x => x.F.CharmWeekKey == week && x.F.CharmWeekFlowers > 0)
            .OrderByDescending(x => x.F.CharmWeekFlowers)
            .ThenByDescending(x => x.F.CharmValue)
            .Take(15)
            .ToList();
        if (ranked.Count == 0)
            return "=====魅力周榜=====\n本周尚无送花记录。";
        var lines = ranked.Select((x, i) =>
        {
            var bonus = config.Charm.WeeklyTopBonuses.FirstOrDefault(b => b.Rank == i + 1);
            var pct = bonus?.CultivationBonusPercent ?? 0;
            return $"{i + 1}.UID{x.P.Id} {x.P.NickName ?? "无名"} 本周花{x.F.CharmWeekFlowers} 魅力{x.F.CharmValue} {(pct > 0 ? $"加成{pct}%" : "")}";
        });
        return $"=====魅力周榜（{week}）=====\n{string.Join("\n", lines)}";
    }

    public async Task<(bool Ok, string Reply)> GiveFlowersAsync(
        string wxId, long targetUid, int count, CancellationToken cancellationToken = default)
    {
        if (count <= 0) return (false, "数量须大于0");
        var sender = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (sender is null) return (false, "请先【注册】");
        var target = await db.Players.FirstOrDefaultAsync(x => x.Id == targetUid, cancellationToken);
        if (target is null) return (false, "对方不存在");
        if (target.WxId == wxId) return (false, "不能给自己送花");

        var sFlags = PlayerFlagsHelper.Load(sender);
        ResetFlowerDaily(sFlags);
        if (sFlags.FlowersSentToday + count > config.Charm.MaxFlowersPerDay)
            return (false, $"每日最多送花{config.Charm.MaxFlowersPerDay}朵");

        var inv = InventoryHelper.Parse(sender.InventoryJson);
        var need = count * config.Charm.FlowersPerGift;
        if (InventoryHelper.Get(inv, "xianhua") < need)
            return (false, $"需要鲜花×{need}（商城可购 xianhua）");
        inv["xianhua"] = InventoryHelper.Get(inv, "xianhua") - need;
        if (inv["xianhua"] <= 0) inv.Remove("xianhua");
        InventoryHelper.Save(sender, inv);

        var tFlags = PlayerFlagsHelper.Load(target);
        EnsureWeek(sFlags);
        EnsureWeek(tFlags);
        var charmGain = count * config.Charm.CharmPerFlower;
        if (!string.IsNullOrEmpty(sender.PartnerWxId) && sender.PartnerWxId == target.WxId)
            charmGain += count * config.Charm.PartnerExtraCharm;

        sFlags.FlowersSentToday += count;
        sFlags.CharmWeekFlowers += count;
        sFlags.CharmValue += charmGain;
        tFlags.CharmValue += charmGain;
        tFlags.CharmWeekFlowers += count;

        PlayerFlagsHelper.Save(sender, sFlags);
        PlayerFlagsHelper.Save(target, tFlags);
        sender.UpdatedAt = target.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🌸向 UID{targetUid} 赠送鲜花×{count}，双方魅力+{charmGain}");
    }

    public async Task<int> GetCultivationBonusPercentAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var week = GetWeekKey();
        var players = await db.Players.AsNoTracking().ToListAsync(cancellationToken);
        var ranked = players
            .Select(p => (P: p, F: PlayerFlagsHelper.Load(p)))
            .Where(x => x.F.CharmWeekKey == week && x.F.CharmWeekFlowers > 0)
            .OrderByDescending(x => x.F.CharmWeekFlowers)
            .ThenByDescending(x => x.F.CharmValue)
            .Take(10)
            .ToList();
        var idx = ranked.FindIndex(x => x.P.WxId == wxId);
        if (idx < 0) return 0;
        var bonus = config.Charm.WeeklyTopBonuses.FirstOrDefault(b => b.Rank == idx + 1);
        return bonus?.CultivationBonusPercent ?? 0;
    }

    public async Task ProcessWeeklyTickAsync(CancellationToken cancellationToken = default)
    {
        var week = GetWeekKey();
        var players = await db.Players.ToListAsync(cancellationToken);
        foreach (var p in players)
        {
            var f = PlayerFlagsHelper.Load(p);
            if (f.CharmWeekKey == week) continue;
            f.CharmWeekKey = week;
            f.CharmWeekFlowers = 0;
            PlayerFlagsHelper.Save(p, f);
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    private static void EnsureWeek(PlayerFlagsState flags)
    {
        var wk = GetWeekKey();
        if (flags.CharmWeekKey == wk) return;
        flags.CharmWeekKey = wk;
        flags.CharmWeekFlowers = 0;
    }

    private static void ResetFlowerDaily(PlayerFlagsState flags)
    {
        var today = DateTime.UtcNow.AddHours(8).ToString("yyyy-MM-dd");
        if (flags.FlowerDailyDate == today) return;
        flags.FlowerDailyDate = today;
        flags.FlowersSentToday = 0;
    }

    private static string GetWeekKey()
    {
        var cn = DateTime.UtcNow.AddHours(8);
        return $"{cn.Year}-W{System.Globalization.ISOWeek.GetWeekOfYear(cn):D2}";
    }
}
