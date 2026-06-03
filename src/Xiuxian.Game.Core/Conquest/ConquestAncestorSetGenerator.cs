using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Equipment;

namespace Xiuxian.Game.Core.Conquest;

public static class ConquestAncestorSetGenerator
{
    public static bool TryParsePart(string? partLabel, out string partCn, out string slot)
    {
        partCn = "";
        slot = "";
        if (string.IsNullOrWhiteSpace(partLabel) ||
            string.Equals(partLabel, "随机", StringComparison.OrdinalIgnoreCase))
            return false;
        if (!ConquestAncestorSetConstants.PartToSlot.TryGetValue(partLabel.Trim(), out slot))
            return false;
        partCn = partLabel.Trim();
        return true;
    }

    public static EquipEntry Create(
        GameConfigStore config,
        ConquestAncestorSetRulesConfigFile rules,
        string? partCn = null)
    {
        var parts = rules.Set.Parts.Count > 0
            ? rules.Set.Parts
            : ConquestAncestorSetConstants.PartToSlot.Keys.ToList();
        partCn ??= parts[Random.Shared.Next(parts.Count)];
        if (!rules.NamePools.TryGetValue(partCn, out var names) || names.Count == 0)
            throw new InvalidOperationException($"祖神套装名称池缺失：{partCn}");
        var displayName = names[Random.Shared.Next(names.Count)];
        var slot = ConquestAncestorSetConstants.PartToSlot[partCn];
        var scale = rules.StatScale;
        var bandKey = scale.RealmBandKey;
        var band = config.EquipmentRealms.RealmBands.FirstOrDefault(b => b.Key == bandKey)
                   ?? config.EquipmentRealms.RealmBands
                       .Where(b => scale.BaseLevel >= b.MinLevel && scale.BaseLevel <= b.MaxLevel)
                       .OrderByDescending(b => b.MinLevel)
                       .FirstOrDefault()
                   ?? config.EquipmentRealms.RealmBands.Last();
        var grade = string.IsNullOrWhiteSpace(scale.Grade) ? "SSS" : scale.Grade;
        var gradeMul = config.EquipmentPowerFormula.GradeMultipliers.GetValueOrDefault(grade, 1.0);
        var statScale = band.StatScale * gradeMul * Math.Max(0.1, scale.PowerMultiplier);
        var slotDef = config.EquipmentStatCaps.SlotPrimary.FirstOrDefault(s => s.Slot == slot)
                      ?? new EquipmentSlotStatDef { Slot = slot, PrimaryStat = "attack" };
        var baseVal = (int)Math.Max(1, Math.Round(10 * statScale));
        var entry = new EquipEntry
        {
            Slot = slot,
            Grade = grade,
            Name = displayName,
            Description = $"{rules.Set.DisplayName}·{partCn}（征伐掉落）",
            RealmBand = band.Key,
            Source = ConquestAncestorSetConstants.SourceConquestAncestor,
            SetKey = rules.Set.SetKey,
            SetName = rules.Set.DisplayName,
            PartCn = partCn,
            Quality = rules.Set.Quality,
            AffixLabel = rules.Set.DisplayName,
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
}
