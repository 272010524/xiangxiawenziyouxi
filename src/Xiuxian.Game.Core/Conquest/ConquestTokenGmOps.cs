using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Gm;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Conquest;

public sealed class ConquestTokenGmOps(
    XiuxianDbContext db,
    GameConfigStore config,
    ILogger<ConquestTokenGmOps> logger)
{
    public async Task<(bool Ok, string Reply)> AdjustTokensAsync(
        string gmWxId, string targetKey, string mode, int amount, CancellationToken ct)
    {
        var (ok, reply, gm, target) = await RequireGmTargetAsync(gmWxId, targetKey, ct);
        if (!ok || target is null) return (ok, reply);
        var key = config.ConquestTokenRules.TokenItemKey;
        var inv = InventoryHelper.Parse(target.InventoryJson);
        var cur = InventoryHelper.Get(inv, key);
        var next = mode switch
        {
            "增加" => cur + amount,
            "减少" => Math.Max(0, cur - amount),
            "设置" => Math.Max(0, amount),
            _ => cur
        };
        if (mode is not ("增加" or "减少" or "设置"))
            return (false, "❌动作须为：增加/减少/设置");
        inv[key] = next;
        if (next <= 0) inv.Remove(key);
        InventoryHelper.Save(target, inv);
        target.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        GmOpsAudit.Log(logger, gmWxId, "征伐令", target, $"{mode} {amount}");
        return (true, $"✅{Display(target)} 征伐令现为 {next}");
    }

    public async Task<(bool Ok, string Reply)> AdjustDailyAsync(
        string gmWxId, string targetKey, string action, int amount, CancellationToken ct)
    {
        var (ok, reply, gm, target) = await RequireGmTargetAsync(gmWxId, targetKey, ct);
        if (!ok || target is null) return (ok, reply);
        var flags = PlayerFlagsHelper.Load(target);
        var conquest = ConquestTokenStateHelper.Load(flags);
        ConquestTokenStateHelper.EnsureDailyReset(conquest, DateTimeOffset.UtcNow, config.ConquestTokenRules.ResetHour,
            config.ConquestTokenRules.MercenaryExpiresAtReset);
        var limit = config.ConquestTokenRules.DailyLimit;
        switch (action)
        {
            case "增加":
                conquest.GmDailyBonus += amount;
                break;
            case "减少":
                conquest.DailyUsed = Math.Min(limit + conquest.GmDailyBonus, conquest.DailyUsed + amount);
                break;
            case "设置":
                conquest.DailyUsed = 0;
                conquest.GmDailyBonus = Math.Max(0, amount);
                break;
            case "无限":
                conquest.GmUnlimitedConquest = true;
                break;
            case "取消无限":
                conquest.GmUnlimitedConquest = false;
                break;
            case "重置":
                conquest.DailyUsed = 0;
                conquest.GmDailyBonus = 0;
                conquest.MercenaryAvailable = 0;
                conquest.MercenaryTokens.Clear();
                break;
            default:
                return (false, "❌动作须为：增加/减少/设置/无限/取消无限/重置");
        }
        PlayerFlagsHelper.Save(target, flags);
        target.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        GmOpsAudit.Log(logger, gmWxId, "征伐次数", target, $"{action} {amount}");
        var remain = ConquestTokenStateHelper.DailyRemaining(conquest, limit, conquest.GmUnlimitedConquest);
        return (true, $"✅{Display(target)} 今日剩余行动 {remain}（已用 {conquest.DailyUsed}/{limit}）");
    }

    private async Task<(bool Ok, string Reply, PlayerEntity? Gm, PlayerEntity? Target)> RequireGmTargetAsync(
        string gmWxId, string targetKey, CancellationToken ct)
    {
        var gm = await db.Players.FirstOrDefaultAsync(x => x.WxId == gmWxId, ct);
        if (gm is null || !PlayerFlagsHelper.IsGm(gm)) return (false, "❌无 GM 权限", null, null);
        var target = await ResolveTargetAsync(targetKey, ct) ?? gm;
        return (true, "", gm, target);
    }

    private async Task<PlayerEntity?> ResolveTargetAsync(string key, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(key) || key is "自己" or "self")
            return null;
        if (long.TryParse(key, out var uid))
            return await db.Players.FirstOrDefaultAsync(x => x.Id == uid, ct);
        return await db.Players.FirstOrDefaultAsync(x => x.WxId == key || x.NickName == key, ct);
    }

    private static string Display(PlayerEntity p) => p.NickName ?? p.WxId;
}
