using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Social;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Social;

public sealed class HireMercenaryService(XiuxianDbContext db, GameConfigStore config) : IHireMercenaryService
{
    public async Task<string> ShowHireMenuAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var flags = PlayerFlagsHelper.Load(p);
        return $"""
            =====雇佣散修=====
            可用次数：{flags.MercenaryCharges}
            当前待命：{(flags.HireMercenaryReady ? "有（消耗雇佣令激活）" : "无")}
            模式：
            ·【雇佣散修#跑环】免费完成当前跑环一环（需次数）
            ·【雇佣散修#讨伐】下次跑环讨伐战力-15%
            ·【雇佣散修#挂机】24h 灵石收益+10%（与通宝叠加）
            【雇佣散修令】消耗令牌 +1 次并激活待命（征伐雇佣见【征伐雇佣令】）
            """;
    }

    public async Task<(bool Ok, string Reply)> UseHireTokenAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var key = config.Economy.HireToken.ItemKey;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (InventoryHelper.Get(inv, key) < 1)
            return (false, $"缺少{config.GetItemName(key)}");
        InventoryHelper.Add(inv, key, -1);
        InventoryHelper.Save(p, inv);
        var flags = PlayerFlagsHelper.Load(p);
        var battles = config.Economy.Effects.TryGetValue(key, out var eff) ? Math.Max(1, eff.AssistBattles) : 1;
        flags.MercenaryCharges += battles;
        flags.HireMercenaryReady = true;
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"✨{config.GetItemName(key)}：散修签约+{battles}次，发【雇佣散修#模式】派遣");
    }

    public async Task<(bool Ok, string Reply)> ActivateMercenaryAsync(string wxId, string mode, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var flags = PlayerFlagsHelper.Load(p);
        if (flags.MercenaryCharges <= 0 && !flags.HireMercenaryReady)
            return (false, "无可用雇佣次数，请先【雇佣令】");

        var m = mode.Trim().ToLowerInvariant();
        switch (m)
        {
            case "跑环":
            case "runring":
                flags.ActiveMercenary = "runring_skip";
                ConsumeCharge(flags);
                break;
            case "讨伐":
            case "taofa":
                flags.ActiveMercenary = "taofa_boost";
                ConsumeCharge(flags);
                break;
            case "挂机":
            case "afk":
                flags.ActiveMercenary = "afk_boost";
                flags.CurrencyBoostUntilUnix = DateTimeOffset.UtcNow.AddHours(24).ToUnixTimeSeconds();
                ConsumeCharge(flags);
                break;
            default:
                return (false, "【雇佣散修#跑环|讨伐|挂机】");
        }

        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, m switch
        {
            "跑环" or "runring" => "⚔️散修已接令：下次【提交跑环】若未满足条件将代劳完成本环（不扣材料）",
            "讨伐" or "taofa" => "⚔️散修随行：下次【跑环讨伐】敌方战力-15%",
            _ => "⚔️散修驻守洞府：24h 灵石类收益+10%"
        });
    }

    private static void ConsumeCharge(PlayerFlagsState flags)
    {
        if (flags.MercenaryCharges > 0) flags.MercenaryCharges--;
        else flags.HireMercenaryReady = false;
    }
}
