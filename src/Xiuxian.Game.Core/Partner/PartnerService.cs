using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Partner;
using Xiuxian.Game.Content;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Partner;

public sealed class PartnerService(XiuxianDbContext db, GameConfigStore config) : IPartnerService
{
    public async Task<string> ShowPartnerAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        if (string.IsNullOrEmpty(p.PartnerWxId))
        {
            var pending = string.IsNullOrEmpty(p.PendingPartnerFromWxId)
                ? ""
                : "\n📩有待处理的结缘请求，发送【同意结缘】";
            return $"""
                =====🧙道侣🧙=====
                👩‍❤‍💋‍👨道侣：无
                {pending}
                =================
                【请求结缘#对方UID】向对方求婚
                【同意结缘】接受请求
                """;
        }
        var mate = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == p.PartnerWxId, cancellationToken);
        var need = config.Partner.BondExpPerLevel * p.PartnerBondLevel;
        return $"""
            =====🧙我的道侣🧙=====
            👩‍❤‍💋‍👨道侣：{mate?.NickName ?? p.PartnerWxId} UID{mate?.Id}
            💒结缘等级：{p.PartnerBondLevel}级 [{p.PartnerBondExp}/{need}]
            📆结缘自：{p.PartnerSinceDate ?? "-"}
            💒加成：生命+{p.PartnerBondLevel * config.Partner.StatBonusPerLevel.Hp}
            =================
            【双修】【解除结缘#UID】
            """;
    }

    public async Task<(bool Ok, string Reply)> RequestPartnerAsync(string wxId, long targetPlayerId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (!string.IsNullOrEmpty(p.PartnerWxId)) return (false, "已有道侣");
        var target = await db.Players.FirstOrDefaultAsync(x => x.Id == targetPlayerId, cancellationToken);
        if (target is null) return (false, "对方不存在（UID见对方【属性】）");
        if (target.WxId == wxId) return (false, "不能与自己结缘");
        if (!string.IsNullOrEmpty(target.PartnerWxId)) return (false, "对方已有道侣");
        target.PendingPartnerFromWxId = wxId;
        target.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"💌已向【{target.NickName ?? target.Id.ToString()}】发送结缘请求，请对方【同意结缘】");
    }

    public async Task<(bool Ok, string Reply)> AcceptPartnerAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (string.IsNullOrEmpty(p.PendingPartnerFromWxId)) return (false, "没有待处理的结缘请求");
        var from = await db.Players.FirstOrDefaultAsync(x => x.WxId == p.PendingPartnerFromWxId, cancellationToken);
        if (from is null) return (false, "请求方已失效");
        if (!string.IsNullOrEmpty(from.PartnerWxId)) return (false, "对方已有道侣");
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        p.PartnerWxId = from.WxId;
        from.PartnerWxId = p.WxId;
        p.PartnerSinceDate = from.PartnerSinceDate = today;
        p.PartnerBondLevel = from.PartnerBondLevel = 1;
        p.PartnerBondExp = from.PartnerBondExp = 0;
        p.PendingPartnerFromWxId = null;
        from.PendingPartnerFromWxId = null;
        p.UpdatedAt = from.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"💒与【{from.NickName ?? "仙友"}】结为道侣！");
    }

    public async Task<(bool Ok, string Reply)> DualCultivateAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (string.IsNullOrEmpty(p.PartnerWxId)) return (false, "尚未结缘");
        var mate = await db.Players.FirstOrDefaultAsync(x => x.WxId == p.PartnerWxId, cancellationToken);
        if (mate is null) return (false, "道侣数据异常");
        p.Cultivation += config.Partner.DualCultivateCultivation;
        mate.Cultivation += config.Partner.DualCultivateCultivation;
        AddBondExp(p);
        AddBondExp(mate);
        p.UpdatedAt = mate.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"💕与道侣双修，修为+{config.Partner.DualCultivateCultivation}，结缘值+{config.Partner.DualCultivateBondExp}");
    }

    public async Task<(bool Ok, string Reply)> BreakPartnerAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (string.IsNullOrEmpty(p.PartnerWxId)) return (false, "没有道侣");
        var mate = await db.Players.FirstOrDefaultAsync(x => x.WxId == p.PartnerWxId, cancellationToken);
        ClearPartner(p);
        if (mate is not null) ClearPartner(mate);
        await db.SaveChangesAsync(cancellationToken);
        return (true, "已解除结缘关系。");
    }

    private void AddBondExp(Infrastructure.Data.Entities.PlayerEntity p)
    {
        p.PartnerBondExp += config.Partner.DualCultivateBondExp;
        var need = config.Partner.BondExpPerLevel * p.PartnerBondLevel;
        while (p.PartnerBondExp >= need && p.PartnerBondLevel < config.Partner.MaxBondLevel)
        {
            p.PartnerBondExp -= need;
            p.PartnerBondLevel++;
            need = config.Partner.BondExpPerLevel * p.PartnerBondLevel;
        }
    }

    private static void ClearPartner(Infrastructure.Data.Entities.PlayerEntity p)
    {
        p.PartnerWxId = null;
        p.PartnerBondLevel = 1;
        p.PartnerBondExp = 0;
        p.PartnerSinceDate = null;
    }
}
