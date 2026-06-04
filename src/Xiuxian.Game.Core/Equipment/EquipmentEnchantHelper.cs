using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.Equipment;

public static class EquipmentEnchantHelper
{
    public static (bool Ok, string? Error, EquipEnchantData? Data) TryEnchant(
        EquipEntry entry, int tierArg, GameConfigStore config, string? tierLabel = null)
    {
        if (!config.IsEquipmentEnchantActive) return (false, "附灵配置未激活", null);
        var tierDef = !string.IsNullOrEmpty(tierLabel)
            ? ResolveTierByLabel(tierLabel, config)
            : ResolveTier(tierArg, config);
        if (tierDef is null) return (false, "附灵阶位无效（1-10 / 仙阶 / 神阶）", null);
        if (tierDef.ArtifactOnly && !entry.IsArtifact && !entry.Name.Contains('仙', StringComparison.Ordinal))
            return (false, "仙阶/神阶仅可附灵仙器", null);

        var quality = RollQuality(config);
        var mult = quality.Quality switch
        {
            "upper" => 1.0,
            "middle" => 0.85,
            _ => 0.7
        };
        var enchant = new EquipEnchantData
        {
            TierKey = tierDef.Key,
            TierDisplay = tierDef.DisplayName,
            Quality = quality.Quality,
            QualityDisplay = quality.Quality switch
            {
                "upper" => "上品",
                "middle" => "中品",
                _ => "下品"
            },
            FlatAttack = (int)(tierDef.FlatAttack * mult),
            FlatDefense = (int)(tierDef.FlatDefense * mult),
            FlatHp = (int)(tierDef.FlatHp * mult)
        };
        if (tierArg >= 10 || tierDef.Key is "xian" or "shen" or "tier_10")
            TryRollSpecial(enchant, config);
        entry.Enchant = enchant;
        entry.AffixLabel = $"{enchant.TierDisplay}{enchant.QualityDisplay}";
        entry.AffixTier = tierArg;
        return (true, null, enchant);
    }

    public static string ScrollKeyForTier(int tierArg) => tierArg switch
    {
        >= 10 => "shijie_fuling",
        _ when tierArg >= 9 => "jiujie_fuling",
        _ => "yijie_fuling"
    };

    public static string ScrollKeyForLabel(string label)
    {
        if (label.Contains("神", StringComparison.Ordinal)) return "shenjie_fuling_fu";
        if (label.Contains("仙", StringComparison.Ordinal)) return "xianjie_fu";
        return "yijie_fuling";
    }

    private static EquipmentEnchantTierDef? ResolveTier(int tierArg, GameConfigStore config)
    {
        if (tierArg >= 1 && tierArg <= 10)
            return config.EquipmentEnchantRules.Tiers.FirstOrDefault(t => t.MinTier <= tierArg && t.MaxTier >= tierArg);
        return config.EquipmentEnchantRules.Tiers.FirstOrDefault(t => t.Key == "xian" || t.Key == "shen");
    }

    public static EquipmentEnchantTierDef? ResolveTierByLabel(string label, GameConfigStore config)
    {
        if (label.Contains("神", StringComparison.Ordinal))
            return config.EquipmentEnchantRules.Tiers.FirstOrDefault(t => t.Key == "shen");
        if (label.Contains("仙", StringComparison.Ordinal))
            return config.EquipmentEnchantRules.Tiers.FirstOrDefault(t => t.Key == "xian");
        return null;
    }

    private static EquipmentEnchantQualityRateDef RollQuality(GameConfigStore config)
    {
        var pool = config.EquipmentEnchantRules.QualityRates;
        var total = pool.Sum(q => q.Weight);
        var roll = Random.Shared.Next(total);
        foreach (var q in pool)
        {
            roll -= q.Weight;
            if (roll <= 0) return q;
        }
        return pool[0];
    }

    private static void TryRollSpecial(EquipEnchantData enchant, GameConfigStore config)
    {
        var denom = config.EquipmentEnchantRules.SpecialAttrDenominator;
        if (denom <= 0 || Random.Shared.Next(denom) != 0) return;
        var pick = config.EquipmentEnchantRules.SpecialAttrs[
            Random.Shared.Next(config.EquipmentEnchantRules.SpecialAttrs.Count)];
        enchant.SpecialKey = pick.Key;
        enchant.SpecialDisplay = pick.Display;
        enchant.SpecialValue = pick.Value;
    }
}
