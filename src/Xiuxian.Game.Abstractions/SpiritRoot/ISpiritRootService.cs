namespace Xiuxian.Game.Abstractions.SpiritRoot;

public interface ISpiritRootService
{
    Task<string> ShowSpiritRootAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ChooseWuxingAsync(string wxId, string elementKey, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> LearnWuxingSkillAsync(string wxId, string skillKey, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> ChooseVariantAsync(string wxId, string variantKey, CancellationToken cancellationToken = default);
}
