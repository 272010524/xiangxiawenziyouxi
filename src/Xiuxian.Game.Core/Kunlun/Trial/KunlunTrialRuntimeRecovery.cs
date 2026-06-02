using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Content;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Kunlun.Trial;

public static class KunlunTrialRuntimeRecovery
{
    public static async Task<int> RecoverPlayersAsync(
        XiuxianDbContext db,
        KunlunTrialCombatStore combatStore,
        GameConfigStore config,
        CancellationToken cancellationToken)
    {
        var dailyLimit = config.KunlunTrialRules.DailyLimit;
        var players = await db.Players
            .Where(p => p.KunlunTrialJson != null && p.KunlunTrialJson != "" && p.KunlunTrialJson != "{}")
            .ToListAsync(cancellationToken);
        var count = 0;
        foreach (var p in players)
        {
            var aux = KunlunTrialStateHelper.Load(p);
            var hadResidue = !string.IsNullOrEmpty(aux.ActiveTrialId) ||
                             aux.CombatLocked ||
                             KunlunTrialStateHelper.IsQueueOrMatchActive(aux);
            if (!hadResidue) continue;
            if (combatStore.GetCombatByWxId(p.WxId) is not null) continue;

            if (aux.EntryConsumed)
            {
                KunlunTrialStateHelper.EnsureDailyReset(aux, DateTimeOffset.UtcNow, config.KunlunTrialRules.ResetHour);
                aux.DailyEntriesUsed = Math.Max(0, aux.DailyEntriesUsed - 1);
                aux.EntryConsumed = false;
            }

            aux.ActiveTrialId = null;
            aux.CombatLocked = false;
            aux.QueuedTrialId = null;
            aux.MatchedTrialId = null;
            aux.QueuedAtUtc = null;
            KunlunTrialStateHelper.Save(p, aux);
            p.UpdatedAt = DateTimeOffset.UtcNow;
            count++;
        }

        if (count > 0)
            await db.SaveChangesAsync(cancellationToken);
        return count;
    }
}
