using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Domain;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.DaoFruit;

public static class DaoFruitRewardHelper
{
    public static long ApplyCultivationMultiplier(PlayerEntity p, long amount)
    {
        var flags = PlayerFlagsHelper.Load(p);
        flags.DaoFruitBuffs ??= new DaoFruitBuffState();
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (flags.DaoFruitBuffs.DoubleExpUntilUnix > now)
            return amount * 2;
        return amount;
    }

    public static void GrantDoubleExpHours(PlayerEntity p, int hours)
    {
        var flags = PlayerFlagsHelper.Load(p);
        flags.DaoFruitBuffs ??= new DaoFruitBuffState();
        var until = DateTimeOffset.UtcNow.AddHours(hours).ToUnixTimeSeconds();
        flags.DaoFruitBuffs.DoubleExpUntilUnix = Math.Max(flags.DaoFruitBuffs.DoubleExpUntilUnix, until);
        PlayerFlagsHelper.Save(p, flags);
    }

    public static void GrantSoulCap(PlayerEntity p, int bonus)
    {
        var flags = PlayerFlagsHelper.Load(p);
        flags.DaoFruitBuffs ??= new DaoFruitBuffState();
        flags.DaoFruitBuffs.SoulCapBonus += bonus;
        PlayerFlagsHelper.Save(p, flags);
    }

    public static int GetSoulCapBonus(PlayerEntity p)
    {
        var flags = PlayerFlagsHelper.Load(p);
        return flags.DaoFruitBuffs?.SoulCapBonus ?? 0;
    }
}
