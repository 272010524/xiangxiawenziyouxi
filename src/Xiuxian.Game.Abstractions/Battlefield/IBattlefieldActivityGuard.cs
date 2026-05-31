namespace Xiuxian.Game.Abstractions.Battlefield;

public interface IBattlefieldActivityGuard
{
    (bool Blocked, string Message) TryBlockCombatActivity(string wxId);
}
