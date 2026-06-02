using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Core.Battlefield;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Kunlun.Trial;

public static class KunlunTrialActivityGuard
{
    public static async Task<(bool Blocked, string Message)> CheckCanStartTrialAsync(
        XiuxianDbContext db,
        KunlunTrialCombatStore combatStore,
        string wxId,
        CancellationToken ct = default)
    {
        if (combatStore.GetCombatByWxId(wxId) is not null)
            return (true, "❌已在昆仑试炼战斗中");

        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "");

        var ambiguous = CheckAmbiguousDualActivity(p);
        if (ambiguous.Blocked) return ambiguous;

        var trial = KunlunTrialStateHelper.Load(p);
        if (trial.CombatLocked || !string.IsNullOrEmpty(trial.ActiveTrialId))
            return (true, "❌已在昆仑试炼中");

        var bf = BattlefieldStateHelper.LoadAux(p);
        if (bf.CombatLocked || !string.IsNullOrEmpty(bf.ActiveCombatId) || BattlefieldStateHelper.IsMatchActive(bf))
            return (true, "❌当前在征伐战场匹配/战斗中，无法进入昆仑试炼");

        return (false, "");
    }

    public static async Task<(bool Blocked, string Message)> CheckCanStartBattlefieldAsync(
        XiuxianDbContext db,
        KunlunTrialCombatStore combatStore,
        string wxId,
        CancellationToken ct = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, "");

        var ambiguous = CheckAmbiguousDualActivity(p);
        if (ambiguous.Blocked) return ambiguous;

        var trial = KunlunTrialStateHelper.Load(p);
        if (trial.CombatLocked || combatStore.GetCombatByWxId(wxId) is not null
            || KunlunTrialStateHelper.IsQueueOrMatchActive(trial))
            return (true, "❌当前在昆仑试炼中，无法参与征伐战场");

        return (false, "");
    }

    public static (bool Blocked, string Message) CheckAmbiguousDualActivity(PlayerEntity p)
    {
        var trial = KunlunTrialStateHelper.Load(p);
        var bf = BattlefieldStateHelper.LoadAux(p);
        if (!string.IsNullOrEmpty(trial.ActiveTrialId) && !string.IsNullOrEmpty(bf.ActiveCombatId))
            return (true, "❌试炼与战场状态异常，请联系 GM 清理");
        if (trial.CombatLocked && bf.CombatLocked)
            return (true, "❌试炼与战场状态异常，请联系 GM 清理");
        return (false, "");
    }
}
