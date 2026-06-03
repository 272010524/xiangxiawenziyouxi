using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.Equipment;

public static class NormalEquipmentGenerator
{
    private static readonly Dictionary<string, string> SlotAliases = new(StringComparer.Ordinal)
    {
        ["武器"] = "weapon", ["剑"] = "weapon", ["枪"] = "weapon",
        ["帽子"] = "hat", ["帽"] = "hat",
        ["衣服"] = "clothes", ["衣"] = "clothes", ["袍"] = "clothes",
        ["手镯"] = "bracelet", ["镯"] = "bracelet",
        ["腰带"] = "belt", ["带"] = "belt",
        ["鞋子"] = "shoes", ["鞋"] = "shoes", ["靴"] = "shoes",
    };

    public static bool TryParseSlot(string label, out string slot) =>
        SlotAliases.TryGetValue(label.Trim(), out slot!);

    public static EquipEntry Generate(
        GameConfigStore config,
        string realmBandKey,
        string slot,
        string? forcedGrade = null,
        Action<string>? onNamePoolFallback = null)
    {
        if (!config.IsNormalEquipmentActive)
            throw new InvalidOperationException("普通装备配置未激活");

        var band = config.EquipmentRealms.RealmBands.FirstOrDefault(b => b.Key == realmBandKey)
                   ?? config.EquipmentRealms.RealmBands.OrderBy(b => b.MinLevel).First();
        var grade = forcedGrade ?? RollGrade(config);
        if (string.Equals(grade, "EX", StringComparison.OrdinalIgnoreCase))
            grade = "SSS";

        var slotDef = config.EquipmentStatCaps.SlotPrimary.FirstOrDefault(s => s.Slot == slot)
                      ?? new EquipmentSlotStatDef { Slot = slot, PrimaryStat = "attack", BaseMultiplier = 1 };
        var gradeMul = config.EquipmentPowerFormula.GradeMultipliers.GetValueOrDefault(grade, 1.0);
        var scale = band.StatScale * gradeMul;
        var baseVal = (int)Math.Max(1, Math.Round(10 * scale));

        var namingLevel = EquipmentNamePoolPicker.NamingLevelForBand(band);
        PickName(config, namingLevel, slot, band, onNamePoolFallback, out var displayName, out var description);

        var entry = new EquipEntry
        {
            Slot = slot,
            Grade = grade,
            Name = displayName,
            Description = description ?? "",
            RealmBand = band.Key,
        };

        switch (slotDef.PrimaryStat)
        {
            case "hp":
                entry.Hp = baseVal * 4;
                entry.Defense = baseVal / 2;
                break;
            case "defense":
                entry.Defense = baseVal * 2;
                entry.Hp = baseVal;
                break;
            default:
                entry.Attack = baseVal * 2;
                entry.Defense = Math.Max(1, baseVal / 3);
                break;
        }

        return entry;
    }

    public static string FormatPowerScore(EquipEntry e, GameConfigStore config)
    {
        var f = config.EquipmentPowerFormula;
        var score = e.Attack * f.AttackWeight + e.Defense * f.DefenseWeight + e.Hp * f.HpWeight;
        return ((long)score).ToString();
    }

    private static string RollGrade(GameConfigStore config)
    {
        var pool = config.EquipmentGradeRates.DefaultRates;
        var total = pool.Sum(x => x.Weight);
        var roll = Random.Shared.NextDouble() * total;
        foreach (var g in pool)
        {
            roll -= g.Weight;
            if (roll <= 0) return g.Grade;
        }
        return "C";
    }

    private static void PickName(
        GameConfigStore config,
        int namingLevel,
        string slot,
        EquipmentRealmBandDef band,
        Action<string>? onFallbackWarn,
        out string displayName,
        out string? description)
    {
        if (EquipmentNamePoolPicker.TryPick(config, namingLevel, slot, out displayName, out description, onFallbackWarn))
            return;

        displayName = $"{band.DisplayName}{EquipmentStateHelper.SlotCn.GetValueOrDefault(slot, slot)}";
        description = $"{displayName}，{band.DisplayName}段普通装备。";
        onFallbackWarn?.Invoke(
            $"level={namingLevel} slot={slot} 无名称池，使用境界段占位名");
    }
}
