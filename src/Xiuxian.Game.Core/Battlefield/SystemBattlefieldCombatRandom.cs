using Xiuxian.Game.Abstractions.Battlefield;

namespace Xiuxian.Game.Core.Battlefield;

public sealed class SystemBattlefieldCombatRandom : IBattlefieldCombatRandom
{
    public int Next(int minInclusive, int maxExclusive) => Random.Shared.Next(minInclusive, maxExclusive);
    public double NextDouble() => Random.Shared.NextDouble();
}
