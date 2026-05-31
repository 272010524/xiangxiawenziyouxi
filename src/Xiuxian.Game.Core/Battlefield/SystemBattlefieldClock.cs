using Xiuxian.Game.Abstractions.Battlefield;

namespace Xiuxian.Game.Core.Battlefield;

public sealed class SystemBattlefieldClock : IBattlefieldClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
