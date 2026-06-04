using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Constitution;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Domain;

public static class DomainBonusCalculator
{
    public static bool IsActive(GameConfigStore config) =>
        string.Equals(config.DomainUpgradeProgression.Status, "active", StringComparison.OrdinalIgnoreCase);

    public static (long Hp, long Atk, long Def, int HpPct, int SoulCapBonus) SumBonuses(
        PlayerEntity p, GameConfigStore config)
    {
        if (!IsActive(config)) return (0, 0, 0, 0, 0);
        var state = ConstitutionStateHelper.Load(p);
        long hp = 0, atk = 0, def = 0;
        var hpPct = 0;
        var soulCap = 0;
        ApplyTrack(config.DomainUpgradeProgression.Tier1, state.Tier1Progress, ref hp, ref atk, ref def, ref hpPct, ref soulCap);
        ApplyTrack(config.DomainUpgradeProgression.Tier2, state.Tier2Progress, ref hp, ref atk, ref def, ref hpPct, ref soulCap);
        return (hp, atk, def, hpPct, soulCap);
    }

    private static void ApplyTrack(
        DomainUpgradeTrackDef track, int progress,
        ref long hp, ref long atk, ref long def, ref int hpPct, ref int soulCap)
    {
        if (progress <= 0 || track.MaxSubLevel <= 0) return;
        var ratio = Math.Min(1.0, progress / (double)track.MaxSubLevel);
        var r = track.CumulativeRewards;
        hp += (long)(r.Hp * ratio);
        atk += (long)(r.Attack * ratio);
        def += (long)(r.Defense * ratio);
        soulCap += (int)(r.SoulCapBonus * ratio);
        if (progress >= track.MaxSubLevel) hpPct += r.HpPercent;
    }
}
