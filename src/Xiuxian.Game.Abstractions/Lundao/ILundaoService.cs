namespace Xiuxian.Game.Abstractions.Lundao;

public interface ILundaoService
{
    Task<string> ShowLundaoAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> RematchAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ChallengeAsync(string wxId, int index, CancellationToken cancellationToken = default);
}
