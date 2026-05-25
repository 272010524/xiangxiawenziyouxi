namespace Xiuxian.Game.Abstractions.Players;

public interface IAfkSettlementService
{
    /// <summary>扫描并结算所有已到上限的挂机，返回本次结算人数。</summary>
    Task<int> SettleAllExpiredAsync(CancellationToken cancellationToken = default);
}
