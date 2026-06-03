using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Gm;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Conquest;

public sealed class ConquestBeastGmOps(
    XiuxianDbContext db,
    ConquestBeastService beast,
    ILogger<ConquestBeastGmOps> logger)
{
    public async Task<(bool Ok, string Reply)> StartAsync(string gmWxId, string targetKey, CancellationToken ct)
    {
        var (ok, reply, _, target) = await RequireGmTargetAsync(gmWxId, targetKey, ct);
        if (!ok || target is null) return (ok, reply);
        var (bOk, bReply) = await beast.GmStartPendingAsync(target.WxId, ct);
        if (bOk) GmOpsAudit.Log(logger, gmWxId, "召唤兽", target, "开启");
        return (bOk, bReply);
    }

    public async Task<(bool Ok, string Reply)> CompleteAsync(string gmWxId, string targetKey, CancellationToken ct)
    {
        var (ok, reply, _, target) = await RequireGmTargetAsync(gmWxId, targetKey, ct);
        if (!ok || target is null) return (ok, reply);
        var (bOk, bReply) = await beast.GmCompleteAsync(target.WxId, ct);
        if (bOk) GmOpsAudit.Log(logger, gmWxId, "召唤兽", target, "完成");
        return (bOk, bReply);
    }

    public async Task<(bool Ok, string Reply)> ClearAsync(string gmWxId, string targetKey, CancellationToken ct)
    {
        var (ok, reply, _, target) = await RequireGmTargetAsync(gmWxId, targetKey, ct);
        if (!ok || target is null) return (ok, reply);
        var (bOk, bReply) = await beast.GmClearAsync(target.WxId, ct);
        if (bOk) GmOpsAudit.Log(logger, gmWxId, "召唤兽", target, "清空");
        return (bOk, bReply);
    }

    private async Task<(bool Ok, string Reply, PlayerEntity? Gm, PlayerEntity? Target)> RequireGmTargetAsync(
        string gmWxId, string targetKey, CancellationToken ct)
    {
        var gm = await db.Players.FirstOrDefaultAsync(x => x.WxId == gmWxId, ct);
        if (gm is null || !Xiuxian.Game.Core.Players.PlayerFlagsHelper.IsGm(gm))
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
