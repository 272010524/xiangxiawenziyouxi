using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.Equipment;

public static class EquipmentNamePoolPicker
{
    private static readonly HashSet<string> ValidConfigSlots = new(StringComparer.OrdinalIgnoreCase)
    {
        "weapon", "armor", "shoes", "helmet", "bracelet", "belt",
    };

    private static readonly Dictionary<string, string> ConfigSlotToRuntime = new(StringComparer.OrdinalIgnoreCase)
    {
        ["weapon"] = "weapon",
        ["armor"] = "clothes",
        ["helmet"] = "hat",
        ["shoes"] = "shoes",
        ["bracelet"] = "bracelet",
        ["belt"] = "belt",
    };

    private static readonly Dictionary<string, string> RuntimeSlotToConfig =
        ConfigSlotToRuntime.ToDictionary(kv => kv.Value, kv => kv.Key, StringComparer.OrdinalIgnoreCase);

    public static int NamingLevelForBand(EquipmentRealmBandDef band) =>
        (band.MinLevel + band.MaxLevel) / 2;

    public static bool TryPick(
        GameConfigStore config,
        int level,
        string runtimeSlot,
        out string name,
        out string? description,
        Action<string>? onFallbackWarn = null)
    {
        name = "";
        description = null;
        if (!RuntimeSlotToConfig.TryGetValue(runtimeSlot, out var configSlot))
            configSlot = runtimeSlot;

        if (string.Equals(config.EquipmentNamePoolsByLevel.Status, "active", StringComparison.OrdinalIgnoreCase))
        {
            var band = config.EquipmentNamePoolsByLevel.Bands
                .FirstOrDefault(b => level >= b.MinLevel && level <= b.MaxLevel);
            if (band?.Slots.TryGetValue(configSlot, out var entries) == true && entries.Count > 0)
            {
                var pick = entries[Random.Shared.Next(entries.Count)];
                name = pick.Name;
                description = string.IsNullOrWhiteSpace(pick.Description) ? null : pick.Description;
                return true;
            }
        }

        if (config.EquipmentNamePools.PoolsBySlot.TryGetValue(runtimeSlot, out var legacy) && legacy.Count > 0)
        {
            name = legacy[Random.Shared.Next(legacy.Count)];
            onFallbackWarn?.Invoke(
                $"equipment_name_pools_by_level 无 level={level} slot={runtimeSlot}，已回退 legacy 名称池");
            return true;
        }

        return false;
    }

    public static IReadOnlyList<string> GetPoolNamesForLevel(GameConfigStore config, int level, string runtimeSlot)
    {
        if (!RuntimeSlotToConfig.TryGetValue(runtimeSlot, out var configSlot))
            configSlot = runtimeSlot;
        var band = config.EquipmentNamePoolsByLevel.Bands
            .FirstOrDefault(b => level >= b.MinLevel && level <= b.MaxLevel);
        if (band?.Slots.TryGetValue(configSlot, out var entries) == true)
            return entries.Select(e => e.Name).ToList();
        return [];
    }

    public static bool IsValidConfigSlot(string slot) => ValidConfigSlots.Contains(slot);
}
