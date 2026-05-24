namespace Xiuxian.Game.Abstractions.Endgame;

public interface IEndgameService
{
    Task<int> GetMaxLevelAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string?> GetLevelCapMessageAsync(string wxId, CancellationToken cancellationToken = default);
    Task<string> ShowAscensionAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> BreakthroughAsync(string wxId, string stageKey, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ChoosePathAsync(string wxId, string pathLabel, CancellationToken cancellationToken = default);
}
