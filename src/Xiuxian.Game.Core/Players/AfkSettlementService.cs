using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Abstractions.Kunlun;
using Xiuxian.Game.Abstractions.LifeSkills;
using Xiuxian.Game.Abstractions.Messages;
using Xiuxian.Game.Abstractions.Players;
using Xiuxian.Game.Abstractions.WeChat;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Kunlun;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Players;

public sealed class AfkSettlementService(
    XiuxianDbContext db,
    GameConfigStore config,
    IPlayerService players,
    ILifeSkillService lifeSkills,
    KunlunCultivationRoomService cultivationRoom,
    IMarchChainService marchChain,
    IPlayerActivityService activity,
    IWeChatSender sender,
    ILogger<AfkSettlementService> logger) : IAfkSettlementService
{
    public async Task<int> SettleAllExpiredAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var list = await db.Players
            .Where(p => p.AfkStartedAt != null && p.AfkType != null)
            .ToListAsync(cancellationToken);

        var count = 0;
        foreach (var p in list)
        {
            if (p.AfkStartedAt is null || string.IsNullOrEmpty(p.AfkType)) continue;
            var maxHours = GetMaxHours(p);
            var elapsed = now - p.AfkStartedAt.Value;
            if (elapsed < TimeSpan.FromHours(maxHours)) continue;

            try
            {
                var (settled, summary) = await SettleOneAsync(p, cancellationToken);
                if (settled)
                {
                    count++;
                    await marchChain.TryContinueChainAfterSettleAsync(p.WxId, cancellationToken);
                    await TryNotifyAsync(p.WxId, summary, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "自动结算挂机失败 WxId={WxId} Type={Type}", p.WxId, p.AfkType);
            }
        }

        if (count > 0)
            logger.LogInformation("自动结算挂机 {Count} 人", count);

        return count;
    }

    private int GetMaxHours(PlayerEntity p) =>
        p.AfkType is "挖矿" or "采药"
            ? config.LifeSkills.MaxAfkHours
            : PlayerFlagsHelper.GetMaxAfkHours(
                p, config.ExpLevels.MaxAfkHours, config.ExpLevels.MaxAfkHoursWithDelayToken);

    private async Task<(bool Settled, string? Summary)> SettleOneAsync(
        PlayerEntity p, CancellationToken cancellationToken)
    {
        var wxId = p.WxId;
        var afkType = p.AfkType!;
        if (afkType is "历练" or "打坐")
        {
            var (ok, msg) = await players.EndAfkAsync(wxId, cancellationToken);
            return (ok, msg);
        }

        if (afkType == KunlunCultivationRoomTexts.AfkType)
        {
            var msg = await cultivationRoom.SettleAndClearAsync(p, notifyPartnerEarlyEnd: true, cancellationToken);
            p.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
            return (true, msg);
        }

        if (afkType is "挖矿" or "采药")
        {
            var (ok, msg) = await lifeSkills.TryAutoSettleGatherAsync(wxId, cancellationToken);
            return (ok, msg);
        }

        return (false, null);
    }

    private async Task TryNotifyAsync(string wxId, string? summary, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(summary)) return;
        var chatId = await activity.GetLastChatIdAsync(wxId, cancellationToken);
        if (string.IsNullOrEmpty(chatId)) return;
        try
        {
            var p = await db.Players.AsNoTracking()
                .FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
            var isGroup = chatId.EndsWith("@chatroom", StringComparison.OrdinalIgnoreCase);
            await sender.SendAsync(OutboundReplyBuilder.ForWxId(
                chatId, wxId, p?.NickName, $"⏰【挂机已满·自动结算】\n{summary}", isGroup), cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "挂机结算通知发送失败 {WxId}", wxId);
        }
    }
}
