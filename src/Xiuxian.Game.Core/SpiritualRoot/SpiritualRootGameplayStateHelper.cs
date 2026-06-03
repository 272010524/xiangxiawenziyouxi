using Xiuxian.Game.Core.Players;

namespace Xiuxian.Game.Core.SpiritualRoot;

public static class SpiritualRootGameplayStateHelper
{
    public static SpiritualRootGameplayState Load(PlayerFlagsState flags)
    {
        flags.SpiritualRoot ??= new SpiritualRootGameplayState();
        return flags.SpiritualRoot;
    }

    public static string? ActiveRootId(SpiritualRootGameplayState st) =>
        st.ActiveRootType switch
        {
            "variant" => st.MutatedRoot,
            "base" => st.BaseRoot,
            _ => st.MutatedRoot ?? st.BaseRoot
        };

    public static void Touch(SpiritualRootGameplayState st) =>
        st.LastChangedAt = DateTimeOffset.UtcNow;
}
