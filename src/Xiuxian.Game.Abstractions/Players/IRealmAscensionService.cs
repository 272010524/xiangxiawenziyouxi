namespace Xiuxian.Game.Abstractions.Players;

public interface IRealmAscensionService
{
    Task<string> ShowRealmAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ChooseAncestorAsync(string wxId, string pathLabel, CancellationToken cancellationToken = default);
}
