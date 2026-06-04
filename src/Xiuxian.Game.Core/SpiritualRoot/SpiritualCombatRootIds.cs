using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.SpiritRoot;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.SpiritualRoot;

public static class SpiritualCombatRootIds
{
    public static string? Resolve(PlayerEntity player)
    {
        var flags = PlayerFlagsHelper.Load(player);
        if (flags.SpiritualRoot is not null)
        {
            var id = SpiritualRootGameplayStateHelper.ActiveRootId(flags.SpiritualRoot);
            if (!string.IsNullOrWhiteSpace(id)) return id;
        }

        var legacy = SpiritRootStateHelper.Load(player);
        if (legacy.VariantKey is not null) return legacy.VariantKey;
        return legacy.WuxingElement;
    }
}
