namespace Xiuxian.Game.Abstractions.Battlefield;

public interface IBattlefieldClock
{
    DateTimeOffset UtcNow { get; }
}
