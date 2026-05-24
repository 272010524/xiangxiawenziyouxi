namespace Xiuxian.Game.Abstractions.Xianqi;

public interface IXianqiService
{
    Task<(bool Ok, string Reply)> ClaimDailyXianqiAsync(string wxId, CancellationToken cancellationToken = default);
}
