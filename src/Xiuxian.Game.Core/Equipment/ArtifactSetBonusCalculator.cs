using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Equipment;

public sealed record ArtifactSetBonusResult(
    string? SetDisplayName,
    int PieceCount,
    long CombatPowerFlat,
    string? ActivationLine,
    string? SummaryLine);

public static class ArtifactSetBonusCalculator
{
    public static bool IsActive(GameConfigStore config) =>
        string.Equals(config.ArtifactSetEffects.Status, "active", StringComparison.OrdinalIgnoreCase)
        && config.ArtifactSetEffects.Sets.Count > 0;

    public static ArtifactSetBonusResult? Resolve(PlayerEntity p, GameConfigStore config)
    {
        if (!IsActive(config)) return null;
        var data = EquipmentStateHelper.Load(p);
        var equipped = new List<EquipEntry>();
        foreach (var slot in EquipmentStateHelper.SlotEmoji.Keys)
        {
            var e = EquipmentStateHelper.GetEquipped(data, slot);
            if (e is not null) equipped.Add(e);
        }
        if (equipped.Count == 0) return null;

        ArtifactSetEffectDef? bestSet = null;
        var bestCount = 0;
        foreach (var set in config.ArtifactSetEffects.Sets)
        {
            var count = CountPieces(equipped, set);
            if (count > bestCount)
            {
                bestCount = count;
                bestSet = set;
            }
        }

        if (bestSet is null || bestCount < 2) return null;

        var tier = SelectTier(bestSet, bestCount);
        if (tier is null) return null;
        var focusPct = tier.FocusPct;
        var hpPct = tier.HpPct;
        var atkPct = tier.AtkPct;
        var defPct = tier.DefPct;
        var cpFlat = tier.CombatPowerBonus;

        var focusName = FocusStatLabel(bestSet.FocusStat);
        var parts = new List<string>();
        if (focusPct > 0) parts.Add($"{focusName}+{focusPct}%");
        if (hpPct > 0) parts.Add($"生命+{hpPct}%");
        if (atkPct > 0) parts.Add($"攻击+{atkPct}%");
        if (defPct > 0) parts.Add($"防御+{defPct}%");
        var summary = parts.Count == 0 ? null : string.Join("，", parts);

        string? activation = null;
        if (bestCount >= 6 && cpFlat > 0)
            activation = $"🆙成功激活套装【{bestSet.DisplayName}】额外增加战力+{cpFlat:N0}";

        return new ArtifactSetBonusResult(bestSet.DisplayName, bestCount, cpFlat, activation, summary);
    }

    public static void ApplyPercentBonuses(
        ref long hp, ref long atk, ref long def,
        ref long hit, ref long dodge, ref long crit, ref long res,
        (long Hp, long Atk, long Def, long Hit, long Dodge, long Crit, long Res) preSet,
        ArtifactSetBonusResult? bonus,
        GameConfigStore config,
        List<EquipEntry> equipped)
    {
        if (bonus is null || !IsActive(config)) return;
        var set = config.ArtifactSetEffects.Sets.FirstOrDefault(s =>
            string.Equals(s.DisplayName, bonus.SetDisplayName, StringComparison.Ordinal));
        if (set is null) return;

        var tier = SelectTier(set, bonus.PieceCount);
        if (tier is null) return;
        var focusPct = tier.FocusPct;
        var hpPct = tier.HpPct;
        var atkPct = tier.AtkPct;
        var defPct = tier.DefPct;

        ApplyFocus(ref hp, ref atk, ref def, ref hit, ref dodge, ref crit, ref res, preSet, set.FocusStat, focusPct);
        if (hpPct > 0) hp += (long)(preSet.Hp * hpPct / 100.0);
        if (atkPct > 0) atk += (long)(preSet.Atk * atkPct / 100.0);
        if (defPct > 0) def += (long)(preSet.Def * defPct / 100.0);
    }

    private static void ApplyFocus(
        ref long hp, ref long atk, ref long def,
        ref long hit, ref long dodge, ref long crit, ref long res,
        (long Hp, long Atk, long Def, long Hit, long Dodge, long Crit, long Res) pre,
        string focusStat,
        int pct)
    {
        if (pct <= 0) return;
        switch (focusStat.ToLowerInvariant())
        {
            case "dodge": dodge += (long)(pre.Dodge * pct / 100.0); break;
            case "hit": hit += (long)(pre.Hit * pct / 100.0); break;
            case "crit": crit += (long)(pre.Crit * pct / 100.0); break;
            case "resilience": res += (long)(pre.Res * pct / 100.0); break;
            case "hp": hp += (long)(pre.Hp * pct / 100.0); break;
            case "atk": atk += (long)(pre.Atk * pct / 100.0); break;
            case "def": def += (long)(pre.Def * pct / 100.0); break;
        }
    }

    /// <summary>取已达成件数对应的最高档位（各档为累计总效果，非叠层相加）。</summary>
    private static ArtifactSetTierBonusDef? SelectTier(ArtifactSetEffectDef set, int pieceCount)
    {
        ArtifactSetTierBonusDef? best = null;
        foreach (var tier in set.Tiers)
        {
            if (pieceCount < tier.Pieces) continue;
            if (best is null || tier.Pieces > best.Pieces) best = tier;
        }
        return best;
    }

    private static int CountPieces(List<EquipEntry> equipped, ArtifactSetEffectDef set)
    {
        var n = 0;
        foreach (var e in equipped)
        {
            if (MatchesSet(e, set)) n++;
        }
        return n;
    }

    private static bool MatchesSet(EquipEntry e, ArtifactSetEffectDef set)
    {
        if (!string.IsNullOrWhiteSpace(e.SetKey)
            && string.Equals(e.SetKey, set.Key, StringComparison.OrdinalIgnoreCase))
            return true;
        if (!string.IsNullOrWhiteSpace(e.SetName)
            && (string.Equals(e.SetName, set.DisplayName, StringComparison.Ordinal)
                || e.SetName.Contains(set.DisplayName, StringComparison.Ordinal)))
            return true;
        if (!string.IsNullOrWhiteSpace(e.AffixLabel)
            && e.AffixLabel.Contains(set.DisplayName, StringComparison.Ordinal))
            return true;
        foreach (var marker in set.NameMarkers)
        {
            if (string.IsNullOrWhiteSpace(marker)) continue;
            if (e.Name.Contains(marker, StringComparison.Ordinal)
                || e.Description.Contains(marker, StringComparison.Ordinal))
                return true;
        }
        return false;
    }

    private static string FocusStatLabel(string focusStat) => focusStat.ToLowerInvariant() switch
    {
        "dodge" => "闪避",
        "hit" => "命中",
        "crit" => "暴击",
        "resilience" => "韧性",
        "hp" => "生命",
        "atk" => "攻击",
        "def" => "防御",
        _ => focusStat
    };
}
