namespace Xiuxian.Game.Abstractions.Battlefield;

public interface IBattlefieldCombatRandom
{
    int Next(int minInclusive, int maxExclusive);
    double NextDouble();
}
