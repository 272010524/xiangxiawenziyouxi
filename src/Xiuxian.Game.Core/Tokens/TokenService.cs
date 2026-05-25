using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.LifeSkills;
using Xiuxian.Game.Abstractions.Players;
using Xiuxian.Game.Abstractions.Tokens;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Tokens;

public sealed class TokenService(
    XiuxianDbContext db,
    GameConfigStore config,
    IPlayerService players,
    ILifeSkillService lifeSkills) : ITokenService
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
        var crystalPerHour = config.ExpLevels.DelaySpiritCrystalPerHour;
        return (true, $"""
            📜已激活延时令：下次挂机上限 {config.ExpLevels.MaxAfkHoursWithDelayToken} 小时
            挂机进行中按小时扣灵晶×{crystalPerHour}（结算时扣除）
            """);
    }

    public async Task<(bool Ok, string Reply)> UseShikongTokenAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】");
        if (string.IsNullOrEmpty(p.AfkType) || p.AfkStartedAt is null)
            return (false, "当前无挂机可结算");
        if (p.AfkType == "打坐")
            return (false, "时空令不能用于【打坐】修炼室，请用【结束打坐】");

        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (InventoryHelper.Get(inv, "shikong_token") < 1) return (false, "需要时空令×1");
        inv["shikong_token"] = InventoryHelper.Get(inv, "shikong_token") - 1;
        if (inv["shikong_token"] <= 0) inv.Remove("shikong_token");
        InventoryHelper.Save(p, inv);
        await db.SaveChangesAsync(ct);

        if (p.AfkType is "历练" or "打坐")
        {
            var (ok, msg) = await players.EndAfkAsync(wxId, ct);
            return (ok, $"⏳时空令·{msg}");
        }

        var (gOk, gMsg) = await lifeSkills.TryAutoSettleGatherAsync(wxId, ct);
        return (gOk, $"⏳时空令·{gMsg ?? "已结算"}");
    }

    public async Task<(bool Ok, string Reply)> StartMarchChainAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】");
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (InventoryHelper.Get(inv, "xingjun_token") < 1) return (false, "需要行军令×1");
        inv["xingjun_token"] = InventoryHelper.Get(inv, "xingjun_token") - 1;
        if (inv["xingjun_token"] <= 0) inv.Remove("xingjun_token");
        InventoryHelper.Save(p, inv);
        var flags = PlayerFlagsHelper.Load(p);
        flags.MarchChainActive = true;
        flags.MarchChainStep = 1;
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        var (_, startMsg) = await players.StartAfkAsync(wxId, "历练", p.CurrentMapId, ct);
        return (true, $"""
            🚩行军令已开启：满后自动 打坐→挖矿→采药
            {startMsg}
            【关闭行军】可中止
            """);
    }

    public async Task<(bool Ok, string Reply)> StopMarchChainAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "请先【注册】");
        var flags = PlayerFlagsHelper.Load(p);
        flags.MarchChainActive = false;
        flags.MarchChainStep = 0;
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, "🚩已关闭行军链");
    }
}
