using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Social;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Social;

public sealed class SocialExtendService(XiuxianDbContext db, GameConfigStore config) : ISocialExtendService
{
    public async Task<(bool Ok, string Reply)> UseDelayTokenAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】");
        if (!string.IsNullOrEmpty(p.AfkType)) return (false, "请先结束当前挂机");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (InventoryHelper.Get(inv, "delay_token") < 1) return (false, "需要延时令×1");
        inv["delay_token"] = InventoryHelper.Get(inv, "delay_token") - 1;
        if (inv["delay_token"] <= 0) inv.Remove("delay_token");
        var flags = PlayerFlagsHelper.Load(p);
        flags.AfkExtendedHours = true;
        PlayerFlagsHelper.Save(p, flags);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"📜下次挂机上限 {config.ExpLevels.MaxAfkHoursWithDelayToken} 小时");
    }

    public async Task<string> ShowNobilityListAsync(CancellationToken ct = default)
    {
        var lines = config.Nobility.Tiers.Select(t =>
            $"·{t.Name}（{t.Key}）{t.CostBoundTianJing}绑定天晶 挂机+{t.AfkBonusPercent}%");
        return $"""
            =====🧙贵族🧙=====
            {string.Join("\n", lines)}
            【购买贵族#key】如购买贵族#baron
            """;
    }

    public async Task<(bool Ok, string Reply)> BuyNobilityAsync(string wxId, string tierKey, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】");
        var tier = config.Nobility.Tiers.FirstOrDefault(t =>
            t.Key.Equals(tierKey, StringComparison.OrdinalIgnoreCase) || t.Name == tierKey);
        if (tier is null) return (false, "贵族档位不存在");
        if (p.BoundTianJing < tier.CostBoundTianJing) return (false, $"需要绑定天晶×{tier.CostBoundTianJing}");
        p.BoundTianJing -= tier.CostBoundTianJing;
        p.NobilityKey = tier.Key;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"👑册封【{tier.Name}】！挂机修为+{tier.AfkBonusPercent}%");
    }

    public async Task<(bool Ok, string Reply)> MarryAsync(string wxId, long targetPlayerId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】");
        if (!string.IsNullOrEmpty(p.SpouseWxId)) return (false, "你已结婚");
        if (!string.IsNullOrEmpty(p.PartnerWxId)) return (false, "已有道侣，请先解除结缘");
        var target = await db.Players.FirstOrDefaultAsync(x => x.Id == targetPlayerId, ct);
        if (target is null) return (false, "对方不存在");
        if (!string.IsNullOrEmpty(target.SpouseWxId)) return (false, "对方已结婚");
        p.SpouseWxId = target.WxId;
        target.SpouseWxId = wxId;
        p.UpdatedAt = target.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"💒与【{target.NickName ?? target.Id.ToString()}】结为道侣（结婚）");
    }
}
