using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Combat;
using Xiuxian.Game.Abstractions.Social;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Social;

public sealed class XianNuService(
    XiuxianDbContext db,
    GameConfigStore config,
    IRealtimeCombatService combat) : IXianNuService
{
    public async Task<string> ShowMenuAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var flags = PlayerFlagsHelper.Load(p);
        var slaves = await db.Players.AsNoTracking()
            .Where(x => x.WxId != wxId)
            .ToListAsync(cancellationToken);
        var mySlaves = slaves.Where(s => PlayerFlagsHelper.Load(s).XianNuMasterWxId == wxId).Take(8).ToList();
        var slaveLines = mySlaves.Count == 0
            ? "（暂无仙奴）"
            : string.Join("\n", mySlaves.Select(s =>
            {
                var f = PlayerFlagsHelper.Load(s);
                return $"·UID{s.Id} {s.NickName ?? "无名"} 身价{f.XianNuContractPrice}灵晶";
            }));
        return $"""
            =====契主与仙奴=====
            你的身价：{(flags.XianNuMasterWxId is null ? "自由" : $"契主契约 {flags.XianNuContractPrice}灵晶")}
            名下仙奴：
            {slaveLines}
            【购买仙奴#UID】基础价{config.XianNu.BaseContractPrice}灵晶+魅力加成
            【赎身】解除契约（{config.XianNu.RansomMultiplier:P0}身价）
            【释放仙奴#UID】
            【仙奴3V3#UID#赌注灵晶】即时对战押注
            """;
    }

    public async Task<(bool Ok, string Reply)> BuyContractAsync(
        string wxId, long targetUid, CancellationToken cancellationToken = default)
    {
        var master = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (master is null) return (false, "请先【注册】");
        var slave = await db.Players.FirstOrDefaultAsync(x => x.Id == targetUid, cancellationToken);
        if (slave is null) return (false, "目标不存在");
        if (slave.WxId == wxId) return (false, "不能买自己");
        var sFlags = PlayerFlagsHelper.Load(slave);
        if (!string.IsNullOrEmpty(sFlags.XianNuMasterWxId))
            return (false, "对方已有契主");
        var mFlags = PlayerFlagsHelper.Load(master);
        var price = config.XianNu.BaseContractPrice + mFlags.CharmValue * config.XianNu.CharmPerContractPrice;
        if (master.SpiritCrystals < price) return (false, $"需要灵晶×{price}");
        master.SpiritCrystals -= price;
        slave.SpiritCrystals += price;
        sFlags.XianNuMasterWxId = wxId;
        sFlags.XianNuContractPrice = price;
        PlayerFlagsHelper.Save(master, mFlags);
        PlayerFlagsHelper.Save(slave, sFlags);
        master.UpdatedAt = slave.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"📜契约成立！UID{targetUid} 成为你的仙奴，身价{price}灵晶");
    }

    public async Task<(bool Ok, string Reply)> RansomSelfAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var flags = PlayerFlagsHelper.Load(p);
        if (string.IsNullOrEmpty(flags.XianNuMasterWxId))
            return (false, "你并非仙奴");
        var master = await db.Players.FirstOrDefaultAsync(x => x.WxId == flags.XianNuMasterWxId, cancellationToken);
        if (master is null)
        {
            flags.XianNuMasterWxId = null;
            flags.XianNuContractPrice = 0;
            PlayerFlagsHelper.Save(p, flags);
            await db.SaveChangesAsync(cancellationToken);
            return (true, "契主已失联，你恢复自由。");
        }
        var cost = (long)(flags.XianNuContractPrice * config.XianNu.RansomMultiplier);
        if (p.SpiritCrystals < cost) return (false, $"赎身需灵晶×{cost}");
        p.SpiritCrystals -= cost;
        master.SpiritCrystals += cost;
        flags.XianNuMasterWxId = null;
        flags.XianNuContractPrice = 0;
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = master.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🕊赎身成功，支付灵晶{cost}，恢复自由身");
    }

    public async Task<(bool Ok, string Reply)> ReleaseSlaveAsync(
        string wxId, long slaveUid, CancellationToken cancellationToken = default)
    {
        var master = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (master is null) return (false, "请先【注册】");
        var slave = await db.Players.FirstOrDefaultAsync(x => x.Id == slaveUid, cancellationToken);
        if (slave is null) return (false, "仙奴不存在");
        var sFlags = PlayerFlagsHelper.Load(slave);
        if (sFlags.XianNuMasterWxId != wxId) return (false, "对方不是你的仙奴");
        sFlags.XianNuMasterWxId = null;
        sFlags.XianNuContractPrice = 0;
        PlayerFlagsHelper.Save(slave, sFlags);
        slave.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"已释放 UID{slaveUid}，恢复自由身");
    }

    private static void Reset3v3Daily(PlayerFlagsState flags)
    {
        var today = DateTime.UtcNow.AddHours(8).ToString("yyyy-MM-dd");
        if (flags.XianNuDailyDate == today) return;
        flags.XianNuDailyDate = today;
        flags.XianNu3v3Today = 0;
    }

    public async Task<(bool Ok, string Reply)> Challenge3v3Async(
        string wxId, long targetUid, long betCrystals, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var flags = PlayerFlagsHelper.Load(p);
        Reset3v3Daily(flags);
        if (flags.XianNu3v3Today >= config.XianNu.Daily3v3Limit)
            return (false, $"今日仙奴3V3已达{config.XianNu.Daily3v3Limit}场");
        flags.XianNu3v3Today++;
        PlayerFlagsHelper.Save(p, flags);
        await db.SaveChangesAsync(cancellationToken);
        return await combat.StartXianNuDuelAsync(wxId, targetUid, betCrystals, cancellationToken);
    }
}
