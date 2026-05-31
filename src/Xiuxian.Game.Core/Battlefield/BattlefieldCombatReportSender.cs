using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Abstractions.Messages;
using Xiuxian.Game.Abstractions.WeChat;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Battlefield;

/// <summary>
/// 征伐战报发送：优先使用结算快照中的 battlefieldChatId，无则降级 lastChatId（由调度服务解析）。
/// </summary>
public sealed class BattlefieldCombatReportSender(
    XiuxianDbContext db,
    IWeChatSender sender,
    ILogger<BattlefieldCombatReportSender> logger)
{
    public async Task<bool> TrySendAsync(
        string wxId,
        string chatId,
        string text,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(chatId))
            return false;
        try
        {
            var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
            var isGroup = chatId.EndsWith("@chatroom", StringComparison.OrdinalIgnoreCase);
            await sender.SendAsync(
                OutboundReplyBuilder.ForWxId(chatId, wxId, p?.NickName, text, isGroup),
                cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Battlefield report delivery failed for {WxId}", wxId);
            return false;
        }
    }
}
