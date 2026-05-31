using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Content;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Battlefield;

public static class BattlefieldRuntimeRecovery
{
    public static async Task<int> RecoverPlayersAsync(
        Infrastructure.Data.XiuxianDbContext db,
        BattlefieldCombatStateStore combatStore,
        GameConfigStore config,
        CancellationToken cancellationToken)
    {
        var weeklyLimit = config.BattlefieldRules.WeeklyMatchLimit;
        var players = await db.Players
            .Where(p => p.BattlefieldJson != null && p.BattlefieldJson != "")
            .ToListAsync(cancellationToken);
        var count = 0;
        foreach (var p in players)
        {
            var aux = BattlefieldStateHelper.LoadAux(p);
            var hadResidue = !string.IsNullOrEmpty(aux.ActiveCombatId) ||
                             aux.CombatLocked ||
                             BattlefieldStateHelper.IsMatchActive(aux);
            if (!hadResidue) continue;

            if (combatStore.GetCombatByWxId(p.WxId) is not null) continue;

            if (aux.EntryConsumed)
            {
                BattlefieldStateHelper.EnsureWeeklyEntries(aux, DateTimeOffset.UtcNow, weeklyLimit);
                aux.WeeklyEntriesUsed = Math.Max(0, aux.WeeklyEntriesUsed - 1);
                aux.EntryConsumed = false;
            }

            aux.ActiveCombatId = null;
            aux.CombatLocked = false;
            aux.BattlefieldChatId = null;
            aux.QueuedSlotKey = null;
            aux.TeamId = null;
            aux.TeamSlot = 0;
            aux.PendingInviteTeamId = null;
            BattlefieldStateHelper.SaveAux(p, aux);
            p.UpdatedAt = DateTimeOffset.UtcNow;
            count++;
        }

        if (count > 0)
            await db.SaveChangesAsync(cancellationToken);
        return count;
    }
}
