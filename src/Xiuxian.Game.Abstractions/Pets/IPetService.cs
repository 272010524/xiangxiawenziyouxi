namespace Xiuxian.Game.Abstractions.Pets;

public interface IPetService
{
    Task<string> ShowPetsAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ClaimStarterPetAsync(string wxId, int templateIndex, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> SetMainPetAsync(string wxId, int index, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> MergePetsAsync(string wxId, CancellationToken cancellationToken = default);
}
