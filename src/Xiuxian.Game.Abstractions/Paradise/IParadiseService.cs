namespace Xiuxian.Game.Abstractions.Paradise;

public interface IParadiseService
{
    Task<string> ShowParadiseAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> PlayDiceAsync(string wxId, string choice, long bet, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> PlayRedPacketAsync(string wxId, string choice, long bet, CancellationToken cancellationToken = default);
}
