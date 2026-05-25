using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Economy;

public static class CurrencyBoostHelper
{
    public static long ApplySpiritStoneBonus(PlayerEntity player, GameConfigStore config, long baseAmount)
    {
        if (baseAmount <= 0) return baseAmount;
        var flags = PlayerFlagsHelper.Load(player);
        if (flags.CurrencyBoostUntilUnix <= DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            return baseAmount;

        var pct = GetActiveBoostPercent(config);
        if (pct <= 0) return baseAmount;
        return baseAmount + (long)(baseAmount * pct / 100.0);
    }

    private static int GetActiveBoostPercent(GameConfigStore config)
    {
        if (config.Economy.Effects.TryGetValue("tongbao_ruyi", out var eff) && eff.SpiritStoneBonusPct > 0)
            return eff.SpiritStoneBonusPct;
        return 15;
    }
}
