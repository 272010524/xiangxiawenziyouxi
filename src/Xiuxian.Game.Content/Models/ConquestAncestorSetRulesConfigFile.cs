namespace Xiuxian.Game.Content.Models;

public sealed class ConquestAncestorSetRulesConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public string Source { get; set; } = "";
    public ConquestAncestorDropDef Drop { get; set; } = new();
    public ConquestAncestorSetMetaDef Set { get; set; } = new();
    public Dictionary<string, List<string>> NamePools { get; set; } = new(StringComparer.Ordinal);
    public ConquestAncestorStatScaleDef StatScale { get; set; } = new();
}

public sealed class ConquestAncestorDropDef
{
    public bool Enabled { get; set; }
    public double BaseChance { get; set; } = 0.01;
    public int PityEvery { get; set; } = 100;
    public bool OnlyOnWin { get; set; } = true;
}

public sealed class ConquestAncestorSetMetaDef
{
    public string SetKey { get; set; } = "ancestor_set";
    public string DisplayName { get; set; } = "祖神套装";
    public string Quality { get; set; } = "ancestor";
    public List<string> Parts { get; set; } = [];
}

public sealed class ConquestAncestorStatScaleDef
{
    public int BaseLevel { get; set; } = 281;
    public string RealmBandKey { get; set; } = "281";
    public string Grade { get; set; } = "SSS";
    public double PowerMultiplier { get; set; } = 1.5;
}
