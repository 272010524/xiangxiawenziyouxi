namespace Xiuxian.Game.Abstractions.Social;

public interface IGomokuService
{
    Task<(bool Ok, string Reply)> PlayAsync(string wxId, string move, CancellationToken ct = default);
}
