namespace Xiuxian.Game.Content.Models;

public sealed class CaveGardenConfigFile
{
    public int MaxPlots { get; set; } = 10;
    public int PlotsPerFarmLevel { get; set; } = 2;
    public int BaseGrowHours { get; set; } = 48;
    public int HoursReducedPerFarmLevel { get; set; } = 2;
    public int MinGrowHours { get; set; } = 12;
    public int DailyFreeSeeds { get; set; } = 3;
    public List<GardenSeedDef> Seeds { get; set; } = [];
}

public sealed class GardenSeedDef
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public int GrowHours { get; set; } = 24;
    public Dictionary<string, long> Rewards { get; set; } = new();
}

public sealed class SpecializationConfigFile
{
    public int MinLevel { get; set; } = 11;
    public List<SpecDef> Specs { get; set; } = [];
    public List<SkillDef> Skills { get; set; } = [];
}

public sealed class SpecDef
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string Desc { get; set; } = "";
}

public sealed class SkillDef
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string Spec { get; set; } = "";
    public int MaxLevel { get; set; } = 10;
    public int AtkPerLevel { get; set; }
    public int DefPerLevel { get; set; }
    public int HpPerLevel { get; set; }
    public int HitPerLevel { get; set; }
    public int DodgePerLevel { get; set; }
    public int CritPerLevel { get; set; }
    public int ResPerLevel { get; set; }
    public long InsightPerLevel { get; set; }
    public long LearnInsight { get; set; }
    public long LearnCultivation { get; set; }
}
