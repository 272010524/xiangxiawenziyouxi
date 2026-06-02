namespace Xiuxian.Game.Content.Models;

public sealed class LevelGrowthRulesConfigFile
{
    public string Status { get; set; } = "draft";
    public List<LevelGrowthBandDef> Bands { get; set; } = [];
}

public sealed class LevelGrowthBandDef
{
    public int MinLevel { get; set; }
    public int MaxLevel { get; set; }
    public int Hp { get; set; }
    public int Attack { get; set; }
    public int Defense { get; set; }
    public int Crit { get; set; }
    public int Dodge { get; set; }
    public int Hit { get; set; }
    public int Resilience { get; set; }
    public int Potential { get; set; }
}
