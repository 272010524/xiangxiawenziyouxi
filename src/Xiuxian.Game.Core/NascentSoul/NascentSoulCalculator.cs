using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.NascentSoul;

public static class NascentSoulCalculator
{
    public static NascentComputedStats Compute(NascentSoulState state, XianYuanCollection? xy = null)
    {
        var apt = new Dictionary<string, int>(StringComparer.Ordinal);
        double sense = 0, life = 0, atk = 0, def = 0;
        double lifePct = 0, atkPct = 0, defPct = 0;

        foreach (var t in state.Tiers.OrderBy(x => x.Tier))
        {
            if (!string.IsNullOrEmpty(t.AptitudeElement))
                apt[t.AptitudeElement] = apt.GetValueOrDefault(t.AptitudeElement) + t.Aptitude;
            sense += t.DivineSense;
            life += t.Life;
            atk += t.Attack;
            def += t.Defense;
            foreach (var sp in t.Specials)
            {
                switch (sp.Kind)
                {
                    case "生命": lifePct += sp.Percent; break;
                    case "攻击": atkPct += sp.Percent; break;
                    case "防御": defPct += sp.Percent; break;
                }
            }
        }

        var levelMul = Math.Max(1, state.Level);
        var baseSense = (int)Math.Round(sense * levelMul);
        var baseLife = (int)Math.Round(life * levelMul * (1 + lifePct / 100.0));
        var baseAtk = (int)Math.Round(atk * levelMul * (1 + atkPct / 100.0));
        var baseDef = (int)Math.Round(def * levelMul * (1 + defPct / 100.0));

        var sensePct = 0.0;
        if (xy is not null)
        {
            baseLife += xy.LifeFlat;
            baseAtk += xy.AttackFlat;
            baseDef += xy.DefenseFlat;
            baseSense += xy.SenseFlat;
            sensePct = xy.SensePct;
            baseLife = (int)Math.Round(baseLife * (1 + xy.LifePct / 100.0));
            baseAtk = (int)Math.Round(baseAtk * (1 + xy.AttackPct / 100.0));
            baseDef = (int)Math.Round(baseDef * (1 + xy.DefensePct / 100.0));
            baseSense = (int)Math.Round(baseSense * (1 + sensePct / 100.0));
        }

        return new NascentComputedStats
        {
            DivineSense = baseSense,
            Life = baseLife,
            Attack = baseAtk,
            Defense = baseDef,
            AptitudeByElement = apt,
            LifePct = lifePct + (xy?.LifePct ?? 0),
            AttackPct = atkPct + (xy?.AttackPct ?? 0),
            DefensePct = defPct + (xy?.DefensePct ?? 0),
            SensePct = sensePct,
        };
    }

    public static NascentTierRoll RollTier(NascentRealmTier tier, NascentSoulConfigFile rules, Random rng)
    {
        var roll = new NascentTierRoll
        {
            Tier = tier.Tier,
            AptitudeElement = rules.AptitudeElements[rng.Next(rules.AptitudeElements.Count)],
            Aptitude = rng.Next(1, tier.CapAptitude + 1),
            DivineSense = RollDecimalStat(tier.CapDivineSense, rng),
            Life = RollDecimalStat(tier.CapLife, rng),
            Attack = RollDecimalStat(tier.CapAttack, rng),
            Defense = RollDecimalStat(tier.CapDefense, rng),
        };
        for (var i = 0; i < tier.SpecialCount; i++)
        {
            var kind = rules.SpecialStatKinds[rng.Next(rules.SpecialStatKinds.Count)];
            roll.Specials.Add(new NascentSpecialBonus
            {
                Kind = kind,
                Percent = RollSpecialPercent(rules, rng),
            });
        }
        return roll;
    }

    public static void ApplyLocks(NascentTierRoll target, NascentTierRoll? previous, IReadOnlyList<string> lockKeys)
    {
        if (previous is null || lockKeys.Count == 0) return;
        foreach (var key in lockKeys)
        {
            switch (key)
            {
                case "资质":
                    target.AptitudeElement = previous.AptitudeElement;
                    target.Aptitude = previous.Aptitude;
                    break;
                case "神识": target.DivineSense = previous.DivineSense; break;
                case "生命": target.Life = previous.Life; break;
                case "攻击": target.Attack = previous.Attack; break;
                case "防御": target.Defense = previous.Defense; break;
            }
        }
        if (!lockKeys.Contains("特殊"))
            return;
        target.Specials = previous.Specials.Select(s => new NascentSpecialBonus { Kind = s.Kind, Percent = s.Percent }).ToList();
    }

    public static int SpiritMarrowCostForLevel(int level, NascentSpiritMarrowCostConfig cfg)
    {
        if (level < 1) level = 1;
        if (level < 20) return cfg.Tier1Base + (level - 1) * 2;
        if (level <= 30) return 40 + (level - 20) * 4;
        if (level <= 40) return 80 + (level - 30) * 6;
        if (level <= 50) return 140 + (level - 40) * 8;
        if (level <= 60) return 220 + (level - 50) * 10;
        if (level <= 70) return 320 + (level - 60) * 13;
        if (level <= 80) return 450 + (level - 70) * 16;
        if (level <= 90) return 610 + (level - 80) * 19;
        if (level <= 100) return 800 + (level - 90) * 23;
        return 1030 + (level - 100) * 26;
    }

    public static long YuanLiRequiredForLevel(int level, NascentYuanLiCurve curve)
    {
        if (level <= 1) return curve.BaseLevel1;
        if (level >= 101) return curve.Level101 + (level - 101) * 50_000L;
        var t = (level - 1) / 99.0;
        var logBase = Math.Log(curve.BaseLevel1);
        var logTop = Math.Log(curve.Level100);
        return (long)Math.Round(Math.Exp(logBase + (logTop - logBase) * t));
    }

    public static TierStatDelta SumTierStats(IReadOnlyList<NascentTierRoll> tiers)
    {
        return new TierStatDelta(
            (int)Math.Round(tiers.Sum(t => t.DivineSense)),
            (int)Math.Round(tiers.Sum(t => t.Life)),
            (int)Math.Round(tiers.Sum(t => t.Attack)),
            (int)Math.Round(tiers.Sum(t => t.Defense)));
    }

    private static double RollDecimalStat(double cap, Random rng)
    {
        var whole = rng.Next(1, (int)Math.Floor(cap) + 1);
        var frac = rng.Next(0, 10) / 10.0;
        var v = whole + frac;
        return Math.Min(cap, Math.Round(v, 1));
    }

    private static double RollSpecialPercent(NascentSoulConfigFile rules, Random rng)
    {
        var minInt = (int)Math.Floor(rules.SpecialPercentMin);
        var maxInt = (int)Math.Floor(rules.SpecialPercentMax);
        var whole = rng.Next(minInt, maxInt + 1);
        var dec = rng.Next((int)(rules.SpecialPercentDecimalMin * 10),
            (int)(rules.SpecialPercentDecimalMax * 10) + 1) / 10.0;
        return Math.Round(whole + dec, 1);
    }

    public readonly record struct TierStatDelta(int Sense, int Life, int Attack, int Defense);
}

public sealed class XianYuanCollection
{
    public Dictionary<string, int> Counts { get; init; } = new(StringComparer.Ordinal);
    public int TotalLevel { get; init; }
    public int LifeFlat { get; init; }
    public int AttackFlat { get; init; }
    public int DefenseFlat { get; init; }
    public int SenseFlat { get; init; }
    public double LifePct { get; init; }
    public double AttackPct { get; init; }
    public double DefensePct { get; init; }
    public double SensePct { get; init; }
}
