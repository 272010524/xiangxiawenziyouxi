using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.Equipment;

public static class ArtifactGenerator
{
    private static readonly string[] DefaultSetKeys = ["youlong", "meiying", "baojun", "emo", "buxiu", "niepan", "poxiao", "caijue"];

    public static EquipEntry Generate(
        GameConfigStore config,
        string realmBandKey,
        string slot,
        string? setKey = null,
        Action<string>? onNamePoolFallback = null)
    {
        var band = config.EquipmentRealms.RealmBands.FirstOrDefault(b => b.Key == realmBandKey)
                   ?? config.EquipmentRealms.RealmBands.OrderByDescending(b => b.MinLevel).First();
        var rule = config.ArtifactForgeRules.ArtifactForgeRules
                       .FirstOrDefault(r => r.RealmBand == realmBandKey)
                   ?? config.ArtifactForgeRules.ArtifactForgeRules.FirstOrDefault()
                   ?? new ArtifactForgeRuleDef { StatScale = 2.0, DisplayRealm = band.DisplayName };

        var scaledBand = new EquipmentRealmBandDef
        {
            Key = band.Key,
            MinLevel = band.MinLevel,
            MaxLevel = band.MaxLevel,
            DisplayName = rule.DisplayRealm.Length > 0 ? rule.DisplayRealm : band.DisplayName,
            StatScale = band.StatScale * rule.StatScale
        };

        setKey ??= DefaultSetKeys[Random.Shared.Next(DefaultSetKeys.Length)];
        var setDef = config.ArtifactSetEffects.Sets.FirstOrDefault(s =>
            string.Equals(s.Key, setKey, StringComparison.OrdinalIgnoreCase));
        var setName = setDef?.DisplayName ?? setKey;

        var namingLevel = EquipmentNamePoolPicker.NamingLevelForBand(band);
        PickName(config, namingLevel, slot, scaledBand, onNamePoolFallback, out var baseName, out _);

        var entry = new EquipEntry
        {
            Slot = slot,
            Name = $"仙·{scaledBand.DisplayName}{baseName}『{setName}』",
            RealmBand = realmBandKey,
            IsArtifact = true,
            SetKey = setDef?.Key ?? setKey,
            SetName = setName,
            Quality = "artifact",
            Source = "artifact_forge"
        };

        EquipmentStatRollEngine.RollArtifact(entry, config, scaledBand);
        RecalcGrowthValue(entry, config);
        return entry;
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
        {
            displayName = StripRealmPrefix(displayName);
            return;
        }
        displayName = EquipmentStateHelper.SlotCn.GetValueOrDefault(slot, slot);
        description = null;
    }

    private static string StripRealmPrefix(string name)
    {
        var idx = name.IndexOf('·');
        return idx >= 0 && idx < name.Length - 1 ? name[(idx + 1)..] : name;
    }

    public static void RecalcGrowthValue(EquipEntry entry, GameConfigStore config)
    {
        if (!config.IsArtifactGrowthActive || entry.GrowthLevel <= 0)
        {
            entry.GrowthValue = 0;
            return;
        }
        var g = ArtifactGrowthHelper.StatDefForSlot(entry.Slot, config);
        entry.GrowthValue = Math.Max(g.Attack, Math.Max(g.Defense, g.Hp)) * entry.GrowthLevel;
    }
}
