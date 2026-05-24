namespace Xiuxian.Game.Abstractions.DaoFruit;

public interface IDaoFruitService
{
    Task<string> ShowDaoFruitHelpAsync(string wxId, CancellationToken cancellationToken = default);
    Task<(bool Ok, string Reply)> OpenDaoFruitAsync(string wxId, CancellationToken cancellationToken = default);
}
