using Xiuxian.Game.Core.Gm;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Players;

/// <summary>天机阁兑换次数与 GM 运维次数分离汇总。</summary>
public static class PlayerRunBonusHelper
{
    public static int GetTianjiBonus(PlayerEntity p, string runKey) =>
        PlayerFlagsHelper.Load(p).TianjiRunBonuses.GetValueOrDefault(runKey);

    public static int GetGmBonus(PlayerEntity p, string runKey) =>
        PlayerFlagsHelper.Load(p).GmRunCountAdjustments.GetValueOrDefault(runKey);

    public static int GetTotalBonus(PlayerEntity p, string runKey) =>
        GetTianjiBonus(p, runKey) + GetGmBonus(p, runKey);
}
