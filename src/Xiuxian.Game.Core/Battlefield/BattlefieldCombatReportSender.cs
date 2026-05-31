using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Abstractions.Messages;
using Xiuxian.Game.Abstractions.Players;
using Xiuxian.Game.Abstractions.WeChat;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Battlefield;

/// <summary>
/// 结算战报按玩家 <see cref="IPlayerActivityService.GetLastChatIdAsync"/> 投递；失败不影响结算。
/// </summary>
public sealed class BattlefieldCombatReportSender(
    XiuxianDbContext db,
    IPlayerActivityService activity,
    IWeChatSender sender,
    ILogger<BattlefieldCombatReportSender> logger)
{
    public async Task DeliverAsync(IReadOnlyDictionary<string, string> reportsByWxId, CancellationToken cancellationToken = default)
    {
        foreach (var (wxId, text) in reportsByWxId)
        {
            if (string.IsNullOrWhiteSpace(text)) continue;
            try
            {
                var chatId = await activity.GetLastChatIdAsync(wxId, cancellationToken);
                if (string.IsNullOrEmpty(chatId))
                {
                    logger.LogDebug("Battlefield report skipped: no lastChatId for {WxId}", wxId);
                    continue;
                }

                var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
                var isGroup = chatId.EndsWith("@chatroom", StringComparison.OrdinalIgnoreCase);
                await sender.SendAsync(
                    OutboundReplyBuilder.ForWxId(chatId, wxId, p?.NickName, text, isGroup),
                    cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Battlefield report delivery failed for {WxId}", wxId);
            }
        }
    }
}
