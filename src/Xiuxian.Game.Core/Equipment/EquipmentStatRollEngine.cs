using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.Equipment;

public static class EquipmentStatRollEngine
{
    public static void RollFull(EquipEntry entry, GameConfigStore config, EquipmentRealmBandDef band, bool allowEx)
    {
        entry.Grade = RollGrade(config, allowEx);
        var gradeMul = config.EquipmentPowerFormula.GradeMultipliers.GetValueOrDefault(entry.Grade, 1.0);
        var scale = band.StatScale * gradeMul;
        ApplyPrimary(entry, scale);
        SetCaps(entry, scale);
        RollSecondaryAffixes(entry, config);
        entry.Grade = EvaluateGrade(entry, config);
        SyncLegacyFlatStats(entry);
    }

    public static void RollArtifact(EquipEntry entry, GameConfigStore config, EquipmentRealmBandDef band)
    {
        entry.IsArtifact = true;
        entry.Grade = RollGrade(config, allowEx: true);
        var gradeMul = config.EquipmentPowerFormula.GradeMultipliers.GetValueOrDefault(entry.Grade, 1.0);
        var scale = band.StatScale * gradeMul;
        ApplyPrimary(entry, scale);
        SetCaps(entry, scale);
        RollArtifactAffixes(entry, config);
        entry.Grade = EvaluateGrade(entry, config);
        SyncLegacyFlatStats(entry);
    }

    public static void RerollOnWash(EquipEntry entry, GameConfigStore config)
    {
        var band = config.EquipmentRealms.RealmBands.FirstOrDefault(b => b.Key == entry.RealmBand)
                   ?? config.EquipmentRealms.RealmBands.OrderBy(b => b.MinLevel).First();
        RollFull(entry, config, band, entry.IsArtifact);
    }

    public static int ResolveWashCost(EquipEntry entry, GameConfigStore config)
    {
        if (!config.IsEquipmentWashActive) return 2;
        var rules = config.EquipmentWashRules;
        var tier = ResolveWashTier(entry);
        entry.WashTierKey = tier;
        var def = rules.CostTiers.FirstOrDefault(t => t.TierKey == tier)
                  ?? rules.CostTiers.FirstOrDefault(t => t.TierKey == "normal")
                  ?? new EquipmentWashCostTierDef { BaseCost = 2, PerNamingLevel = 2 };
        var namingLevel = EquipmentNamePoolPicker.NamingLevelForBand(
            config.EquipmentRealms.RealmBands.FirstOrDefault(b => b.Key == entry.RealmBand)
            ?? new EquipmentRealmBandDef { MinLevel = 1 });
        var cost = def.BaseCost + def.PerNamingLevel * Math.Max(0, namingLevel - 1);
        cost += (entry.WashCount / 10) * rules.ExtraCostPerTenWashes;
        return Math.Max(1, cost);
    }

    public static string ResolveWashTier(EquipEntry entry)
    {
        if (entry.Name.Contains("祖神", StringComparison.Ordinal) || entry.Quality == "ancestor")
            return "ancestor";
        if (!string.IsNullOrEmpty(entry.SetName) && entry.SetName.Contains('仙', StringComparison.Ordinal))
            return "xianqi_set";
        if (entry.IsArtifact || entry.Name.Contains("金仙", StringComparison.Ordinal) || entry.Name.Contains('仙', StringComparison.Ordinal))
            return "jinxian";
        return "normal";
    }

    public static double ComputePowerScore(EquipEntry e, GameConfigStore config)
    {
        var f = config.EquipmentPowerFormula;
        double sum = e.Attack * f.AttackWeight + e.Defense * f.DefenseWeight + e.Hp * f.HpWeight;
        foreach (var a in e.Affixes)
        {
            if (a.Key is EquipmentAffixCatalog.AllFourStats or EquipmentAffixCatalog.AllPotential)
            {
                sum += a.Value * f.FourDimWeight * 4;
                continue;
            }
            var w = EquipmentAffixCatalog.PotentialPool.Contains(a.Key) ? f.PotentialWeight : f.FourDimWeight;
            sum += a.Value * w;
        }
        if (e.Enchant is not null)
            sum += e.Enchant.FlatAttack * f.AttackWeight + e.Enchant.FlatDefense * f.DefenseWeight
                   + e.Enchant.FlatHp * f.HpWeight;
        return sum;
    }

    public static double CapPowerScore(EquipEntry e, GameConfigStore config)
    {
        var f = config.EquipmentPowerFormula;
        return e.CapAttack * f.AttackWeight + e.CapDefense * f.DefenseWeight + e.CapHp * f.HpWeight
               + e.CapAttack * f.FourDimWeight * 2;
    }

    private static string RollGrade(GameConfigStore config, bool allowEx)
    {
        var rates = config.EquipmentGradeRates;
        foreach (var rare in rates.RareGradeRates.OrderByDescending(r => r.Denominator))
        {
            if (rare.ArtifactOnly && !allowEx) continue;
            if (Random.Shared.Next(rare.Denominator) == 0)
                return rare.Grade;
        }
        var pool = rates.NormalUniformGrades.Count > 0
            ? rates.NormalUniformGrades
            : ["S", "A", "B", "C", "D", "E"];
        return pool[Random.Shared.Next(pool.Count)];
    }

    private static void ApplyPrimary(EquipEntry entry, double scale)
    {
        var baseVal = (int)Math.Max(8, Math.Round(40 * scale));
        entry.Attack = entry.Defense = entry.Hp = 0;
        switch (entry.Slot)
        {
            case "weapon" or "bracelet":
                entry.Attack = baseVal * 2;
                entry.CapAttack = (int)(baseVal * 2.5);
                break;
            case "clothes" or "shoes":
                entry.Defense = baseVal * 2;
                entry.CapDefense = (int)(baseVal * 2.5);
                break;
            default:
                entry.Hp = baseVal * 4;
                entry.CapHp = (int)(baseVal * 5);
                break;
        }
        if (entry.CapAttack == 0) entry.CapAttack = baseVal;
        if (entry.CapDefense == 0) entry.CapDefense = baseVal;
        if (entry.CapHp == 0) entry.CapHp = baseVal * 2;
    }

    private static void SetCaps(EquipEntry entry, double scale)
    {
        var jitter = 0.85 + Random.Shared.NextDouble() * 0.15;
        if (entry.Attack > 0) entry.Attack = (int)(entry.Attack * jitter);
        if (entry.Defense > 0) entry.Defense = (int)(entry.Defense * jitter);
        if (entry.Hp > 0) entry.Hp = (int)(entry.Hp * jitter);
    }

    private static void RollArtifactAffixes(EquipEntry entry, GameConfigStore config)
    {
        entry.Affixes.Clear();
        var roll = config.IsArtifactForgeActive
            ? config.ArtifactForgeRules.ArtifactAffix
            : null;
        var onlyOne = config.EquipmentGradeRates.AffixRoll.OnlyOneSecondaryDenominator > 0
                      && Random.Shared.Next(config.EquipmentGradeRates.AffixRoll.OnlyOneSecondaryDenominator) == 0;
        var count = onlyOne ? 1 : 2;

        var thirdDenom = roll?.ThirdAffixDenominator ?? 1000;
        var fourthDenom = roll?.FourthAffixGivenThirdDenominator ?? 1000;
        var forceThird = roll?.ExMandatoryThirdAffix == true && entry.Grade == "EX";
        if (forceThird || (thirdDenom > 0 && Random.Shared.Next(thirdDenom) == 0))
            count = Math.Max(count, 3);
        if (count >= 3 && fourthDenom > 0 && Random.Shared.Next(fourthDenom) == 0)
            count = 4;

        AppendAffixLines(entry, count, config.EquipmentGradeRates.AffixRoll.FourDimWeightPercent);
        if (forceThird && entry.Affixes.Count < 3)
            AppendSpecialAffix(entry, EquipmentAffixCatalog.AllFourStats);
    }

    private static void RollSecondaryAffixes(EquipEntry entry, GameConfigStore config)
    {
        entry.Affixes.Clear();
        var roll = config.EquipmentGradeRates.AffixRoll;
        var onlyOne = roll.OnlyOneSecondaryDenominator > 0
                      && Random.Shared.Next(roll.OnlyOneSecondaryDenominator) == 0;
        var count = onlyOne ? 1 : 2;
        if (entry.IsArtifact && Random.Shared.NextDouble() < roll.ThirdAffixArtifactProbability)
            count = Math.Max(count, 3);
        if (count >= 3 && roll.FourthAffixGivenThirdDenominator > 0
                       && Random.Shared.Next(roll.FourthAffixGivenThirdDenominator) == 0)
            count = 4;

        AppendAffixLines(entry, count, roll.FourDimWeightPercent);
    }

    private static void AppendAffixLines(EquipEntry entry, int count, int fourDimWeightPercent)
    {
        string? thirdKind = null;
        for (var i = 0; i < count; i++)
        {
            if (i >= 2)
            {
                var kind = thirdKind ?? (Random.Shared.Next(2) == 0
                    ? EquipmentAffixCatalog.AllFourStats
                    : EquipmentAffixCatalog.AllPotential);
                if (i == 2) thirdKind = kind;
                else kind = kind == EquipmentAffixCatalog.AllFourStats
                    ? EquipmentAffixCatalog.AllPotential
                    : EquipmentAffixCatalog.AllFourStats;
                AppendSpecialAffix(entry, kind);
                continue;
            }
            var pool = Random.Shared.Next(100) < fourDimWeightPercent
                ? EquipmentAffixCatalog.FourDimPool
                : EquipmentAffixCatalog.PotentialPool;
            var key = pool[Random.Shared.Next(pool.Length)];
            entry.Affixes.Add(new EquipAffixLine { Key = key, Value = Random.Shared.Next(4, 120) });
        }
    }

    private static void AppendSpecialAffix(EquipEntry entry, string kind) =>
        entry.Affixes.Add(new EquipAffixLine { Key = kind, Value = Random.Shared.Next(30, 200) });

    private static string EvaluateGrade(EquipEntry entry, GameConfigStore config)
    {
        var cap = CapPowerScore(entry, config);
        if (cap <= 0) return entry.Grade;
        var ratio = ComputePowerScore(entry, config) / cap;
        var thresholds = config.EquipmentPowerFormula.GradeThresholds;
        if (thresholds.Count == 0)
            return ratio >= 0.95 && entry.IsArtifact ? "EX" : entry.Grade;
        foreach (var t in thresholds.OrderByDescending(x => x.MinCapRatio))
        {
            if (ratio >= t.MinCapRatio)
                return t.Grade;
        }
        return "E";
    }

    private static void SyncLegacyFlatStats(EquipEntry entry)
    {
        foreach (var a in entry.Affixes)
        {
            switch (a.Key)
            {
                case EquipmentAffixCatalog.Crit:
                case EquipmentAffixCatalog.Hit:
                    entry.Attack += a.Value / 4;
                    break;
                case EquipmentAffixCatalog.Dodge:
                case EquipmentAffixCatalog.Tenacity:
                    entry.Defense += a.Value / 4;
                    break;
                case EquipmentAffixCatalog.AllFourStats:
                    entry.Attack += a.Value / 6;
                    entry.Defense += a.Value / 6;
                    break;
            }
        }
    }
}
