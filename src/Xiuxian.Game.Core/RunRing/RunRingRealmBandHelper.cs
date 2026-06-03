using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.RunRing;

internal static class RunRingRealmBandHelper
{
    private static readonly string[] Slots = ["weapon", "hat", "clothes", "bracelet", "belt", "shoes"];

    public static EquipmentRealmBandDef BandForLevel(GameConfigStore config, int playerLevel) =>
        config.EquipmentRealms.RealmBands
            .Where(b => playerLevel >= b.MinLevel && playerLevel <= b.MaxLevel)
            .OrderByDescending(b => b.MinLevel)
            .FirstOrDefault()
        ?? config.EquipmentRealms.RealmBands.OrderByDescending(b => b.MinLevel).First();

    public static EquipmentRealmBandDef LowerBand(GameConfigStore config, int playerLevel, int levelsBelow)
    {
        var current = BandForLevel(config, playerLevel);
        var targetLevel = Math.Max(1, current.MinLevel - levelsBelow);
        return config.EquipmentRealms.RealmBands
            .Where(b => targetLevel >= b.MinLevel && targetLevel <= b.MaxLevel)
            .OrderByDescending(b => b.MinLevel)
            .FirstOrDefault()
               ?? config.EquipmentRealms.RealmBands.OrderBy(b => b.MinLevel).First();
    }

    public static (string RealmKey, string Slot) PickEquipmentRequirement(
        GameConfigStore config, int playerLevel, bool forceLowerRealm, int levelsBelow)
    {
        var band = forceLowerRealm
            ? LowerBand(config, playerLevel, levelsBelow)
            : BandForLevel(config, playerLevel);
        var slot = Slots[Random.Shared.Next(Slots.Length)];
        return (band.Key, slot);
    }
}
