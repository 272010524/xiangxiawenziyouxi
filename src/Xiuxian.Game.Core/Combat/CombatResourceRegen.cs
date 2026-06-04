using Xiuxian.Game.Content;

namespace Xiuxian.Game.Core.Combat;

internal static class CombatResourceRegen
{
    public static void TickMpSoul(CombatSession session, GameConfigStore config, DateTimeOffset now)
    {
        if (!config.IsResourceEnergyActive) return;
        var sp = config.ResourceEnergyRules.SpiritPower;
        var so = config.ResourceEnergyRules.SoulPower;
        var elapsed = (now - session.LastResourceRegenAt).TotalSeconds;
        if (elapsed < sp.RegenIntervalSeconds) return;
        var ticks = (int)(elapsed / sp.RegenIntervalSeconds);
        session.LastResourceRegenAt = now;
        session.PlayerMp = Math.Min(session.PlayerMaxMp, session.PlayerMp + sp.RegenPerTick * ticks);
        if (session.Team.TryGetValue(session.WxId, out var me))
            me.Mp = Math.Min(me.MaxMp, me.Mp + sp.RegenPerTick * ticks);
    }
}
