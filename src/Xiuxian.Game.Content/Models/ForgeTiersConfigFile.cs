namespace Xiuxian.Game.Content.Models;

public sealed class ForgeTiersConfigFile
{
    public int PerPage { get; set; } = 4;
    public List<ForgeTierDef> Tiers { get; set; } = [];
    public Dictionary<string, string> SlotTypes { get; set; } = new();
}

public sealed class ForgeTierDef
{
    public string Label { get; set; } = "";
    public int MinLevel { get; set; }
    public int MaxLevel { get; set; }
    public string BaseOre { get; set; } = "xuantie";
    public int BaseOreCost { get; set; }
    public List<ForgeTierOreDef> Ores { get; set; } = [];
}

public sealed class ForgeTierOreDef
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public int Cost { get; set; }
    public string EquipLevels { get; set; } = "";
}
