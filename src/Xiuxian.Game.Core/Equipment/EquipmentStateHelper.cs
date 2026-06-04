using System.Text.Json;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Equipment;

public sealed class ZhengfaEquipmentData
{
    public List<EquipEntry> Bag { get; set; } = [];
    public Dictionary<string, int> Equipped { get; set; } = new();
    public bool RefineEnabled { get; set; } = true;
    public bool AffixEnabled { get; set; } = true;
    public int WeaponRefineLevel { get; set; }
    public Dictionary<string, int> AffixScrolls { get; set; } = new();
    public Dictionary<string, SlotRefineProgress> SlotRefine { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public EquipmentTransferSession Transfer { get; set; } = new();
    public ArtifactBlankForgeSession BlankForge { get; set; } = new();
    public ArtifactGrowthTransferSession GrowthTransfer { get; set; } = new();
    public int NextBagId { get; set; } = 1;
}

public sealed class ArtifactBlankForgeSession
{
    public List<int> MaterialBagIds { get; set; } = [];
}

public sealed class ArtifactGrowthTransferSession
{
    public int? FirstBagId { get; set; }
    public int? SecondBagId { get; set; }
}

public sealed class SlotRefineProgress
{
    public int Level { get; set; }
    public int Exp { get; set; }
}

public sealed class EquipmentTransferSession
{
    public int? SourceBagId { get; set; }
    public int? TargetBagId { get; set; }
}

public sealed class EquipEntry
{
    public int Id { get; set; }
    public string Slot { get; set; } = "weapon";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Grade { get; set; } = "C";
    public int Attack { get; set; }
    public int Defense { get; set; }
    public int Hp { get; set; }
    public int CapAttack { get; set; }
    public int CapDefense { get; set; }
    public int CapHp { get; set; }
    public int WashCount { get; set; }
    public int AffixTier { get; set; }
    public string AffixLabel { get; set; } = "";
    public int RefineBonus { get; set; }
    public bool Locked { get; set; }
    public string RealmBand { get; set; } = "";
    public string Source { get; set; } = "";
    public string SetKey { get; set; } = "";
    public string SetName { get; set; } = "";
    public string PartCn { get; set; } = "";
    public string Quality { get; set; } = "";
    public string WashTierKey { get; set; } = "normal";
    public bool IsArtifact { get; set; }
    public int GrowthLevel { get; set; }
    public int GrowthValue { get; set; }
    public int GrowthFedProgress { get; set; }
    public List<EquipAffixLine> Affixes { get; set; } = [];
    public EquipEnchantData? Enchant { get; set; }
}

public sealed class EquipAffixLine
{
    public string Key { get; set; } = "";
    public int Value { get; set; }
}

public sealed class EquipEnchantData
{
    public string TierKey { get; set; } = "";
    public string TierDisplay { get; set; } = "";
    public string Quality { get; set; } = "middle";
    public string QualityDisplay { get; set; } = "中品";
    public int FlatAttack { get; set; }
    public int FlatDefense { get; set; }
    public int FlatHp { get; set; }
    public string? SpecialKey { get; set; }
    public string? SpecialDisplay { get; set; }
    public double SpecialValue { get; set; }
}

public static class EquipmentStateHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static readonly Dictionary<string, string> SlotEmoji = new()
    {
        ["weapon"] = "⚔", ["hat"] = "🎩", ["clothes"] = "🥋",
        ["bracelet"] = "🏵", ["belt"] = "🎗", ["shoes"] = "👟"
    };

    public static readonly Dictionary<string, string> SlotCn = new()
    {
        ["weapon"] = "武器", ["hat"] = "帽子", ["clothes"] = "衣服",
        ["bracelet"] = "手镯", ["belt"] = "腰带", ["shoes"] = "鞋子"
    };

    public static ZhengfaEquipmentData LoadFromFlags(Players.PlayerFlagsState flags)
    {
        if (string.IsNullOrWhiteSpace(flags.EquipmentJson))
            return new ZhengfaEquipmentData();
        try { return JsonSerializer.Deserialize<ZhengfaEquipmentData>(flags.EquipmentJson, JsonOpts) ?? new(); }
        catch { return new ZhengfaEquipmentData(); }
    }

    public static void SaveToFlags(Players.PlayerFlagsState flags, ZhengfaEquipmentData data) =>
        flags.EquipmentJson = JsonSerializer.Serialize(data, JsonOpts);

    public static ZhengfaEquipmentData Load(PlayerEntity p)
    {
        var flags = Players.PlayerFlagsHelper.Load(p);
        if (string.IsNullOrWhiteSpace(flags.EquipmentJson))
            return MigrateFromLegacy(p);
        return LoadFromFlags(flags);
    }

    public static void Save(PlayerEntity p, ZhengfaEquipmentData data)
    {
        var flags = Players.PlayerFlagsHelper.Load(p);
        SaveToFlags(flags, data);
        Players.PlayerFlagsHelper.Save(p, flags);
        SyncLegacyJson(p, data);
    }

    private static ZhengfaEquipmentData MigrateFromLegacy(PlayerEntity p)
    {
        var data = new ZhengfaEquipmentData();
        if (!string.IsNullOrEmpty(p.EquippedWeaponJson))
        {
            try
            {
                using var doc = JsonDocument.Parse(p.EquippedWeaponJson);
                var atk = doc.RootElement.TryGetProperty("attack", out var a) ? a.GetInt32() : 10;
                var name = doc.RootElement.TryGetProperty("name", out var n) ? n.GetString() ?? "凡铁剑" : "凡铁剑";
                var id = data.NextBagId++;
                data.Bag.Add(new EquipEntry { Id = id, Slot = "weapon", Name = name, Attack = atk, Grade = "C" });
                data.Equipped["weapon"] = id;
            }
            catch { /* ignore */ }
        }
        if (data.Bag.Count == 0)
            SeedStarter(data);
        return data;
    }

    public static void SeedStarter(ZhengfaEquipmentData data)
    {
        void Add(string slot, string name, int atk, int def, int hp, string grade)
        {
            var id = data.NextBagId++;
            data.Bag.Add(new EquipEntry { Id = id, Slot = slot, Name = name, Attack = atk, Defense = def, Hp = hp, Grade = grade });
            data.Equipped[slot] = id;
        }
        Add("weapon", "炼气青锋枪", 24, 0, 0, "B");
        Add("clothes", "炼气布衣", 0, 18, 40, "C");
        data.AffixScrolls["yijie_fuling"] = 1;
        data.AffixScrolls["shijie_fuling"] = 0;
    }

    private static void SyncLegacyJson(PlayerEntity p, ZhengfaEquipmentData data)
    {
        var w = data.Bag.FirstOrDefault(e => data.Equipped.GetValueOrDefault("weapon") == e.Id);
        if (w is not null)
            p.EquippedWeaponJson = JsonSerializer.Serialize(new { name = w.Name, attack = w.Attack, defense = 0, realm = "" }, JsonOpts);
        var c = data.Bag.FirstOrDefault(e => data.Equipped.GetValueOrDefault("clothes") == e.Id);
        if (c is not null)
            p.EquippedArmorJson = JsonSerializer.Serialize(new { name = c.Name, attack = 0, defense = c.Defense, realm = "" }, JsonOpts);
    }

    public static EquipEntry? GetEquipped(ZhengfaEquipmentData data, string slot)
    {
        if (!data.Equipped.TryGetValue(slot, out var id)) return null;
        return data.Bag.FirstOrDefault(e => e.Id == id);
    }

    public static string FormatSetTag(EquipEntry e) =>
        string.IsNullOrWhiteSpace(e.SetName) ? "" : $"【{e.SetName}】";
}
