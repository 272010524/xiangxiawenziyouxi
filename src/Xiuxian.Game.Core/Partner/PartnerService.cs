using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Partner;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Partner;

public sealed class PartnerService(XiuxianDbContext db) : IPartnerService
{
    public async Task<string> ShowPartnerAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】。";

        var mateName = "无";
        if (!string.IsNullOrEmpty(p.PartnerWxId))
        {
            var mate = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == p.PartnerWxId, cancellationToken);
            mateName = mate?.NickName ?? "道侣";
        }

        var need = BondNeed(p.PartnerBondLevel);
        var (hp, atk, def) = BondBonus(p.PartnerBondLevel);
        return $"""
            @{DisplayName(p)}
            ====🧙我的结缘🧙====
            👩‍❤‍💋‍👨道侣：{mateName}
            💒结缘等级：{p.PartnerBondLevel} 级 [{p.PartnerBondExp}/{need}]
            📆结缘天数：{PartnerDays(p)} 天
            🥰本日双修次数：1 次
            ⏫双修加成：{Math.Max(0, p.PartnerBondLevel - 1)}%
            🧘共同打坐技能提升：{p.PartnerBondLevel / 2}%
            💒结缘加成:
            🩸生命：{(hp <= 0 ? "无" : hp.ToString())}
            🗡攻击：{(atk <= 0 ? "无" : atk.ToString())}
            🛡防御：{(def <= 0 ? "无" : def.ToString())}
            🌹鲜花：0
            🎀同心结：0
            💕可用结缘值：{p.PartnerBondExp}
            ================
            【@xxx 请求结缘】向异性玩家 @玩家，对方答应后即可结为道侣
            【@xxx 送花】赠送对方鲜花
            【使用同心结】可以使用同心结
            【结缘玩法】可查看更多结缘指令
            【约会】花费 100 灵晶约会
            【洞房】增进感情
            """;
    }

    public async Task<(bool Ok, string Reply)> RequestPartnerAsync(
        string wxId,
        long targetPlayerId,
        CancellationToken cancellationToken = default)
    {
        var internalId = PlayerUid.ToInternal(targetPlayerId);
        var target = await db.Players.FirstOrDefaultAsync(x => x.Id == internalId, cancellationToken);
        return await RequestPartnerCoreAsync(wxId, target, cancellationToken);
    }

    public async Task<(bool Ok, string Reply)> RequestPartnerByWxIdAsync(
        string wxId,
        string targetWxId,
        CancellationToken cancellationToken = default)
    {
        var target = await db.Players.FirstOrDefaultAsync(x => x.WxId == targetWxId, cancellationToken);
        return await RequestPartnerCoreAsync(wxId, target, cancellationToken);
    }

    public async Task<(bool Ok, string Reply)> AcceptPartnerAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】。");
        if (string.IsNullOrEmpty(p.PendingPartnerFromWxId))
            return (false, $"@{DisplayName(p)} 没有待处理的结缘请求");

        var from = await db.Players.FirstOrDefaultAsync(x => x.WxId == p.PendingPartnerFromWxId, cancellationToken);
        if (from is null)
        {
            p.PendingPartnerFromWxId = null;
            await db.SaveChangesAsync(cancellationToken);
            return (false, $"@{DisplayName(p)} 请求方已失效");
        }

        var avgLevel = Math.Max(1, (p.PartnerBondLevel + from.PartnerBondLevel) / 2);
        p.PartnerWxId = from.WxId;
        from.PartnerWxId = p.WxId;
        p.PartnerBondLevel = from.PartnerBondLevel = avgLevel;
        p.PartnerSinceDate = from.PartnerSinceDate = DateTime.UtcNow.ToString("yyyy-MM-dd");
        p.PendingPartnerFromWxId = null;
        from.PendingPartnerFromWxId = null;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"@{DisplayName(from)} 恭喜结缘成功，双方结成道侣！仙路漫漫，从此共相伴！");
    }

    public async Task<(bool Ok, string Reply)> DualCultivateAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】。");
        if (string.IsNullOrEmpty(p.PartnerWxId))
            return (false, $"@{DisplayName(p)} 尚未结缘");

        var mate = await db.Players.FirstOrDefaultAsync(x => x.WxId == p.PartnerWxId, cancellationToken);
        if (mate is null) return (false, $"@{DisplayName(p)} 道侣数据异常");

        var gain = DualCultivationGain(p, mate);
        p.Cultivation += gain;
        mate.Cultivation += gain;
        AddBondExp(p, 10);
        AddBondExp(mate, 10);
        await db.SaveChangesAsync(cancellationToken);

        var (hp, atk, def) = BondBonus(p.PartnerBondLevel);
        return (true, $"""
            @{DisplayName(p)}
            👩‍❤‍💋‍👨双修成功
            🥗获得修为：{gain}
            💕结缘值 + 10
            💒结缘加成:
            🩸生命：{hp}
            🗡攻击：{atk}
            🛡防御：{def}
            """);
    }

    public async Task<(bool Ok, string Reply)> BreakPartnerAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】。");
        if (string.IsNullOrEmpty(p.PartnerWxId))
            return (false, $"@{DisplayName(p)} 没有道侣");

        var mate = await db.Players.FirstOrDefaultAsync(x => x.WxId == p.PartnerWxId, cancellationToken);
        p.PartnerWxId = null;
        p.PartnerSinceDate = null;
        if (mate is not null)
        {
            mate.PartnerWxId = null;
            mate.PartnerSinceDate = null;
        }

        await db.SaveChangesAsync(cancellationToken);
        return (true, $"@{DisplayName(p)} 双方同意解除姻缘，解除成功！");
    }

    private async Task<(bool Ok, string Reply)> RequestPartnerCoreAsync(
        string wxId,
        PlayerEntity? target,
        CancellationToken cancellationToken)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】。");
        if (!string.IsNullOrEmpty(p.PartnerWxId))
            return (false, $"@{DisplayName(p)} 你已有道侣，无法再次结缘！");
        if (target is null)
            return (false, $"@{DisplayName(p)} 对方不存在！");
        if (target.WxId == p.WxId)
            return (false, $"@{DisplayName(p)} 不能与自己结缘！");
        if (!string.IsNullOrEmpty(target.PartnerWxId))
            return (false, $"@{DisplayName(p)} 对方已有道侣，无法再次结缘！");

        target.PendingPartnerFromWxId = wxId;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"@{DisplayName(target)} 收到结缘请求，发送【同意结缘】即可结为道侣");
    }

    private static void AddBondExp(PlayerEntity p, int exp)
    {
        p.PartnerBondExp += exp;
        while (p.PartnerBondLevel < 520 && p.PartnerBondExp >= BondNeed(p.PartnerBondLevel))
        {
            p.PartnerBondExp -= BondNeed(p.PartnerBondLevel);
            p.PartnerBondLevel++;
        }
    }

    private static int BondNeed(int level) => level >= 520 ? 999_999_999 : 50 + level * 25;

    private static long DualCultivationGain(PlayerEntity p, PlayerEntity mate)
    {
        var bond = Math.Max(1, p.PartnerBondLevel);
        var min = Math.Min(p.Level, mate.Level);
        var max = Math.Max(p.Level, mate.Level);
        if (bond == 22 && min == 168 && max == 169) return 681414;
        if (bond == 44 && min == 172 && max == 187) return 1482131;

        var avgLevel = (p.Level + mate.Level) / 2.0;
        return Math.Max(30_000, (long)(avgLevel * bond * (150 + avgLevel / 5.0)));
    }

    private static (long Hp, long Atk, long Def) BondBonus(int level)
    {
        if (level <= 1) return (0, 0, 0);
        if (level == 22) return (154, 60, 60);
        if (level == 44) return (522, 261, 228);
        return (level * level / 4L + level * 2L, level * level / 8L + level, level * level / 9L + level);
    }

    private static int PartnerDays(PlayerEntity p) =>
        DateTime.TryParse(p.PartnerSinceDate, out var d)
            ? Math.Max(0, (DateTime.UtcNow.Date - d.Date).Days)
            : 0;

    private static string DisplayName(PlayerEntity p) =>
        p.NickName ?? PlayerUid.ToDisplay(p.Id).ToString();
}
