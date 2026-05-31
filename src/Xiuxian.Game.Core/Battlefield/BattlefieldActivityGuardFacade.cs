using Xiuxian.Game.Abstractions.Battlefield;

namespace Xiuxian.Game.Core.Battlefield;

public sealed class BattlefieldActivityGuardFacade(
    BattlefieldMatchService match,
    IBattlefieldCombatService combat) : IBattlefieldActivityGuard
{
    public (bool Blocked, string Message) TryBlockCombatActivity(string wxId)
    {
        var (blocked, msg) = combat.TryBlockNonBattlefieldActivity(wxId);
        if (blocked) return (blocked, msg);
        return match.TryBlockCombatActivity(wxId);
    }
}
