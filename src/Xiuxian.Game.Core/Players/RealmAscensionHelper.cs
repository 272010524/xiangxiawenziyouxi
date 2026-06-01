using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Players;

public static class RealmAscensionHelper
{
    public static bool IsActive(GameConfigStore config) =>
        string.Equals(config.RealmAscension.Status, "active", StringComparison.OrdinalIgnoreCase);

    public static string ResolveRealmName(GameConfigStore config, PlayerEntity p)
    {
        var flags = PlayerFlagsHelper.Load(p);
        if (IsActive(config) && config.RealmLevels.Bands.Count > 0)
            return RealmDisplayResolver.Resolve(config, p.Level, flags.RealmBranch);
        return config.GetRealmName(p.Level);
    }

    public static void SyncRealmName(PlayerEntity p, GameConfigStore config)
    {
        p.RealmName = ResolveRealmName(config, p);
    }

    public static RealmMaterialTier? GetMaterialTier(GameConfigStore config, int level) =>
        config.RealmAscension.MaterialTiers
            .FirstOrDefault(t => level >= t.MinLevel && level <= t.MaxLevel);

    /// <summary>升到 <paramref name="targetLevel"/> 所需材料（例：280→281 时 targetLevel=281）。</summary>
    public static IReadOnlyList<RealmItemCost> GetCostsToReachLevel(GameConfigStore config, int targetLevel)
    {
        if (!IsActive(config) || targetLevel < 281)
            return [];

        var tier = GetMaterialTier(config, targetLevel);
        return tier?.CostsPerLevel ?? [];
    }

    /// <summary>从当前等级再升 1 级所需材料；Lv.360 为祖神择道门槛（不直接升到 361）。</summary>
    public static IReadOnlyList<RealmItemCost> GetCostsForLevelUpFrom(GameConfigStore config, int currentLevel)
    {
        if (!IsActive(config) || currentLevel < 280)
            return [];

        var gate = config.RealmAscension.AncestorAscension.GateLevel;
        if (currentLevel == gate)
            return config.RealmAscension.AncestorAscension.Costs;

        return GetCostsToReachLevel(config, currentLevel + 1);
    }

    public static bool HasMaterials(PlayerEntity p, IReadOnlyList<RealmItemCost> costs)
    {
        if (costs.Count == 0) return true;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        foreach (var c in costs)
        {
            if (InventoryHelper.Get(inv, c.ItemKey) < c.Count)
                return false;
        }
        return true;
    }

    public static void DeductMaterials(PlayerEntity p, IReadOnlyList<RealmItemCost> costs)
    {
        if (costs.Count == 0) return;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        foreach (var c in costs)
            InventoryHelper.Add(inv, c.ItemKey, -c.Count);
        InventoryHelper.Save(p, inv);
    }

    public static string FormatMissingMaterials(GameConfigStore config, IReadOnlyList<RealmItemCost> costs)
    {
        var parts = costs.Select(c => $"{config.GetItemName(c.ItemKey)}×{c.Count}");
        return $"❌当前境界需要{string.Join(" ", parts)}";
    }

    public static int GetAncestorLevelUps(PlayerEntity p)
    {
        var flags = PlayerFlagsHelper.Load(p);
        if (string.IsNullOrEmpty(flags.RealmBranch) || p.Level < 361)
            return 0;
        return p.Level - 360;
    }

    public static void ApplyAncestorLevelGains(PlayerEntity p, GameConfigStore config)
    {
        var g = config.RealmAscension.AncestorGrowth;
        p.UnallocatedPotential += g.PotentialPerLevel;
        p.PotConstitution += g.SecondaryPerLevel / 4;
        p.PotStrength += g.SecondaryPerLevel / 4;
        p.PotEndurance += g.SecondaryPerLevel / 4;
        p.PotAgility += g.SecondaryPerLevel / 4;
    }

    public static bool TryGateLevelUp(
        GameConfigStore config,
        PlayerEntity p,
        PlayerFlagsState flags,
        out string? blockReply,
        out bool pendingAncestorOnly)
    {
        pendingAncestorOnly = false;
        blockReply = null;
        if (!IsActive(config))
            return true;

        var gateLevel = config.RealmAscension.AncestorAscension.GateLevel;
        if (flags.PendingAncestorChoice && p.Level == gateLevel)
        {
            pendingAncestorOnly = true;
            blockReply = "🔥请选择成为创世祖神还是灭世祖魔，请回复祖神境界#选择";
            return false;
        }

        var costs = GetCostsForLevelUpFrom(config, p.Level);
        if (costs.Count > 0 && !HasMaterials(p, costs))
        {
            blockReply = FormatMissingMaterials(config, costs);
            return false;
        }

        if (p.Level == config.RealmAscension.AncestorAscension.GateLevel &&
            costs.Count > 0 &&
            HasMaterials(p, costs))
        {
            flags.PendingAncestorChoice = true;
            PlayerFlagsHelper.Save(p, flags);
            pendingAncestorOnly = true;
            blockReply = "🔥请选择成为创世祖神还是灭世祖魔，请回复祖神境界#选择";
            return false;
        }

        return true;
    }

    public static void ApplyAfterLevelUp(GameConfigStore config, PlayerEntity p, int oldLevel)
    {
        if (!IsActive(config))
        {
            p.RealmName = config.GetRealmName(p.Level);
            return;
        }

        var costs = GetCostsToReachLevel(config, p.Level);
        if (costs.Count > 0)
            DeductMaterials(p, costs);

        if (p.Level >= 361)
            ApplyAncestorLevelGains(p, config);

        SyncRealmName(p, config);
    }
}
