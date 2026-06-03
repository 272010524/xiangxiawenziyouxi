using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Equipment;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Conquest;

public static class ConquestAncestorSetDropService
{
    public static bool IsActive(GameConfigStore config) =>
        config.IsConquestAncestorSetActive;

    public static bool ShouldDrop(ConquestBeastState beast, ConquestAncestorSetRulesConfigFile rules)
    {
        if (!rules.Drop.Enabled) return false;
        var pity = rules.Drop.PityEvery;
        if (pity > 0 && beast.AncestorDropWinsSincePity >= pity)
            return true;
        return Random.Shared.NextDouble() < rules.Drop.BaseChance;
    }

    public static (bool Dropped, string? DropLine) TryRollOnWin(
        PlayerEntity p,
        PlayerFlagsState flags,
        ConquestBeastState beast,
        GameConfigStore config)
    {
        if (!IsActive(config)) return (false, null);
        var rules = config.ConquestAncestorSetRules;
        if (!rules.Drop.Enabled) return (false, null);
        if (!string.Equals(rules.Source, "conquest_beast", StringComparison.OrdinalIgnoreCase))
            return (false, null);

        beast.AncestorDropWinsSincePity++;
        if (!ShouldDrop(beast, rules))
            return (false, null);

        var entry = AddToBag(flags, config, rules, null);
        beast.AncestorDropWinsSincePity = 0;
        PushDropRecord(beast, entry);
        var line = $"✨征伐灵兽掉落祖神套装：{entry.Name}";
        return (true, line);
    }

    public static (EquipEntry Entry, string Message) GrantToBag(
        PlayerFlagsState flags,
        GameConfigStore config,
        ConquestBeastState? beast,
        string? partCn = null)
    {
        var rules = config.ConquestAncestorSetRules;
        if (partCn is "随机")
            partCn = null;
        var entry = AddToBag(flags, config, rules, partCn);
        if (beast is not null)
            PushDropRecord(beast, entry);
        return (entry, $"✅已发放【{rules.Set.DisplayName}】{entry.PartCn}·{entry.Name} 背包#{entry.Id}");
    }

    private static EquipEntry AddToBag(
        PlayerFlagsState flags,
        GameConfigStore config,
        ConquestAncestorSetRulesConfigFile rules,
        string? partCn)
    {
        var entry = ConquestAncestorSetGenerator.Create(config, rules, partCn);
        var data = EquipmentStateHelper.LoadFromFlags(flags);
        entry.Id = data.NextBagId++;
        data.Bag.Add(entry);
        EquipmentStateHelper.SaveToFlags(flags, data);
        return entry;
    }

    private static void PushDropRecord(ConquestBeastState beast, EquipEntry entry)
    {
        beast.AncestorDrops.Insert(0, new ConquestAncestorDropRecord
        {
            AtUtc = DateTimeOffset.UtcNow,
            PartCn = entry.PartCn,
            Name = entry.Name,
            BagId = entry.Id,
            Source = entry.Source,
        });
        if (beast.AncestorDrops.Count > ConquestAncestorSetConstants.MaxDropRecords)
            beast.AncestorDrops.RemoveRange(
                ConquestAncestorSetConstants.MaxDropRecords,
                beast.AncestorDrops.Count - ConquestAncestorSetConstants.MaxDropRecords);
    }
}
