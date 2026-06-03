using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Gm;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Conquest;

public sealed class ConquestAncestorSetGmOps(
    XiuxianDbContext db,
    GameConfigStore config,
    ILogger<ConquestAncestorSetGmOps> logger)
{
    public async Task<(bool Ok, string Reply)> GrantAsync(
        string gmWxId, string targetKey, string? partLabel, CancellationToken ct)
    {
        if (!ConquestAncestorSetDropService.IsActive(config))
            return (false, "❌祖神套装掉落配置未激活");
        var (ok, reply, _, target) = await RequireGmTargetAsync(gmWxId, targetKey, ct);
        if (!ok || target is null) return (ok, reply);
        if (!string.IsNullOrWhiteSpace(partLabel) &&
            !string.Equals(partLabel, "随机", StringComparison.OrdinalIgnoreCase) &&
            !ConquestAncestorSetGenerator.TryParsePart(partLabel, out _, out _))
            return (false, "❌部位须为：随机/武器/衣服/帽子/腰带/手镯/鞋子");
        var flags = PlayerFlagsHelper.Load(target);
        var beast = ConquestBeastStateHelper.Load(flags);
        var (_, msg) = ConquestAncestorSetDropService.GrantToBag(
            flags, config, beast, string.Equals(partLabel, "随机", StringComparison.OrdinalIgnoreCase) ? null : partLabel);
        PlayerFlagsHelper.Save(target, flags);
        target.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        GmOpsAudit.Log(logger, gmWxId, "祖神套装", target, partLabel ?? "随机");
        return (true, msg);
    }

    private async Task<(bool Ok, string Reply, PlayerEntity? Gm, PlayerEntity? Target)> RequireGmTargetAsync(
        string gmWxId, string targetKey, CancellationToken ct)
    {
        var gm = await db.Players.FirstOrDefaultAsync(x => x.WxId == gmWxId, ct);
        if (gm is null || !PlayerFlagsHelper.IsGm(gm))
            return (false, "❌无 GM 权限", null, null);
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
}
