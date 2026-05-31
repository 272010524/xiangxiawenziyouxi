using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Abstractions.Messages;
using Xiuxian.Game.Abstractions.Players;
using Xiuxian.Game.Abstractions.WeChat;
using Xiuxian.Game.Content;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Battlefield;

public sealed class BattlefieldReportDispatchService(
    BattlefieldPendingReportStore store,
    GameConfigStore config,
    BattlefieldCombatReportSender sender,
    IPlayerActivityService activity,
    ILogger<BattlefieldReportDispatchService> logger)
{
    public void EnqueueFromSettlement(
        IReadOnlyList<(string WxId, string? ChatId, string Text)> entries)
    {
        if (entries.Count == 0) return;
        var file = store.Load();
        var now = DateTimeOffset.UtcNow;
        foreach (var (wxId, chatId, text) in entries)
        {
            if (string.IsNullOrWhiteSpace(text)) continue;
            file.Reports.Add(new BattlefieldPendingReport
            {
                Id = Guid.NewGuid().ToString("N"),
                WxId = wxId,
                ChatId = chatId,
                Text = text,
                Status = BattlefieldPendingReportStatus.Pending,
                CreatedAt = now,
                NextRetryAt = now
            });
        }
        store.Save(file);
    }

    public async Task ProcessPendingAsync(CancellationToken cancellationToken = default)
    {
        var file = store.Load();
        if (file.Reports.Count == 0) return;
        var now = DateTimeOffset.UtcNow;
        var rules = config.BattlefieldRules.Combat.ReportDispatch;
        var changed = false;
        foreach (var report in file.Reports.Where(r =>
                     r.Status == BattlefieldPendingReportStatus.Pending &&
                     (r.NextRetryAt is null || r.NextRetryAt <= now)).ToList())
        {
            changed = true;
            try
            {
                var chatId = await ResolveChatIdAsync(report, cancellationToken);
                if (string.IsNullOrEmpty(chatId))
                {
                    logger.LogWarning("Battlefield report skipped: no chatId for {WxId}", report.WxId);
                    report.LastError = "no_chat_id";
                    report.RetryCount++;
                    if (report.RetryCount >= rules.MaxRetryCount)
                        report.Status = BattlefieldPendingReportStatus.Failed;
                    else
                        report.NextRetryAt = now.AddSeconds(rules.RetryIntervalSeconds);
                    continue;
                }

                var ok = await sender.TrySendAsync(report.WxId, chatId, report.Text, cancellationToken);
                if (ok)
                {
                    report.Status = BattlefieldPendingReportStatus.Sent;
                    report.LastError = null;
                }
                else
                {
                    report.RetryCount++;
                    report.LastError = "send_failed";
                    if (report.RetryCount >= rules.MaxRetryCount)
                        report.Status = BattlefieldPendingReportStatus.Failed;
                    else
                        report.NextRetryAt = now.AddSeconds(rules.RetryIntervalSeconds);
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Battlefield report dispatch error for {WxId}", report.WxId);
                report.RetryCount++;
                report.LastError = ex.GetType().Name;
                if (report.RetryCount >= rules.MaxRetryCount)
                    report.Status = BattlefieldPendingReportStatus.Failed;
                else
                    report.NextRetryAt = now.AddSeconds(rules.RetryIntervalSeconds);
            }
        }

        if (changed)
        {
            file.Reports.RemoveAll(r => r.Status == BattlefieldPendingReportStatus.Sent);
            store.Save(file);
        }
    }

    private async Task<string?> ResolveChatIdAsync(BattlefieldPendingReport report, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(report.ChatId))
            return report.ChatId;
        return await activity.GetLastChatIdAsync(report.WxId, ct);
    }
}
