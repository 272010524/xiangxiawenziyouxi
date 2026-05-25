namespace Xiuxian.Game.Content.Models;

public sealed class CodexConfigFile
{
    public int PotentialPerSet { get; set; } = 2;
    public int PotentialPerMapSet { get; set; } = 5;
    public int ShardsPerEntry { get; set; } = 1;
    public List<CodexEntryDef> Entries { get; set; } = [];
}

public sealed class CodexEntryDef
{
    public int Id { get; set; }
    public int MapId { get; set; }
    public string Name { get; set; } = "";
    public string ShardItem { get; set; } = "";
    public string Story { get; set; } = "";
    public int Hp { get; set; }
    public int Attack { get; set; }
    public int Defense { get; set; }
}

public sealed class PetsConfigFile
{
    public int MergeSameTierCost { get; set; } = 2;
    public List<PetTemplate> Templates { get; set; } = [];
}

public sealed class PetTemplate
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public int Tier { get; set; }
    public int Atk { get; set; }
    public int Def { get; set; }
    public int Hp { get; set; }
}

public sealed class FishingConfigFile
{
    public int DailyLimit { get; set; } = 5;
    public List<FishingZone> Zones { get; set; } = [];
    public List<FishingReward> Rewards { get; set; } = [];
}

public sealed class FishingZone
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int MinLevel { get; set; }
}

public sealed class FishingReward
{
    public string Item { get; set; } = "";
    public int Min { get; set; }
    public int Max { get; set; }
    public int Weight { get; set; }
    public bool IsStones { get; set; }
}
