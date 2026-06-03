namespace Xiuxian.Game.Abstractions.SpiritRoot;

public interface ISpiritualRootGameplayService
{
    Task<string> ShowRootAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ChooseBaseRootAsync(string wxId, string seriesKey, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ChooseVariantRootAsync(string wxId, string seriesKey, CancellationToken cancellationToken = default);
    Task<string> ShowSkillsAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> LearnSkillAsync(string wxId, string skillNameOrKey, CancellationToken cancellationToken = default);
}
