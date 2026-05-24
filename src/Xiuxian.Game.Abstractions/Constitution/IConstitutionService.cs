namespace Xiuxian.Game.Abstractions.Constitution;

public interface IConstitutionService
{
    Task<string> ShowConstitutionAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> AwakenConstitutionAsync(string wxId, string constitutionKey, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> SwitchConstitutionAsync(string wxId, string constitutionKey, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> SetDomainAsync(string wxId, bool enabled, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> UpgradeDomainAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> LearnDivineSkillAsync(string wxId, string skillKey, CancellationToken cancellationToken = default);
}
