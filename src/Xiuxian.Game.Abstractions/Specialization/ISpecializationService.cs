namespace Xiuxian.Game.Abstractions.Specialization;

public interface ISpecializationService
{
    Task<string> ShowSpecializationAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ChooseSpecAsync(string wxId, string specKey, CancellationToken cancellationToken = default);
    Task<string> ShowSkillsAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> LearnSkillAsync(string wxId, string skillKey, CancellationToken cancellationToken = default);
}
