using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Treasures;

public static class TreasureSlotHelper
{
    public static int GetMaxSlots(PlayerEntity player, GameConfigStore config)
    {
        var max = config.Treasures.MaxSlots;
        var flags = PlayerFlagsHelper.Load(player);
        if (flags.TreasureBonusSlots <= 0) return max;
        if (flags.CurrencyBoostUntilUnix <= DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            return max;
        return max + flags.TreasureBonusSlots;
    }
}
