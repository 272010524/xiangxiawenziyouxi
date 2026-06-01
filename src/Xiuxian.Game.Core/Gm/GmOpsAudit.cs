using Microsoft.Extensions.Logging;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Gm;

internal static class GmOpsAudit
{
    public static void Log(ILogger logger, string gmWxId, string action, PlayerEntity target, string detail) =>
        logger.LogInformation(
            "GM审计 {Action} 操作者={GmWxId} 目标={TargetWxId}({TargetNick}) {Detail}",
            action,
            gmWxId,
            target.WxId,
            target.NickName ?? "",
            detail);
}
