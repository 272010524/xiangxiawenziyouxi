namespace Xiuxian.Game.Content.Models;

public sealed class RealmLevelsConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string? Status { get; set; }
    public int Version { get; set; } = 1;
    public List<RealmLevelBand> Bands { get; set; } = [];
}

public sealed class RealmLevelBand
{
    public int MinLevel { get; set; }
    public int MaxLevel { get; set; }
    public string RealmKey { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public bool UseDetailedAwakening { get; set; }
    public string? AncestorPrefix { get; set; }
}

public sealed class RealmExpCurveConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string? Status { get; set; }
    public int Version { get; set; } = 1;
    public string CurveType { get; set; } = "anchor-linear";
    public List<ExpAnchor> Anchors { get; set; } = [];
    public List<ExpSourceMultiplier> SourceMultipliers { get; set; } = [];
}

public sealed class ExpSourceMultiplier
{
    public string Source { get; set; } = "";
    public double Multiplier { get; set; } = 1.0;
    public int UnlockLevel { get; set; }
}

public sealed class RealmAscensionRequirementsConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string? Status { get; set; }
    public int Version { get; set; } = 1;
    public RealmOverflowPolicy OverflowPolicy { get; set; } = new();
    public List<RealmMaterialTier> MaterialTiers { get; set; } = [];
    public RealmAncestorAscension AncestorAscension { get; set; } = new();
    public RealmAncestorGrowth AncestorGrowth { get; set; } = new();
    public List<RealmBonusMilestone> BonusMilestones { get; set; } = [];
}

public sealed class RealmOverflowPolicy
{
    public bool Enabled { get; set; } = true;
    public bool PreserveOnMissingMaterials { get; set; } = true;
}

public sealed class RealmMaterialTier
{
    public int MinLevel { get; set; }
    public int MaxLevel { get; set; }
    public string Label { get; set; } = "";
    public List<RealmItemCost> CostsPerLevel { get; set; } = [];
    public double BonusPercentPerLevel { get; set; }
}

public sealed class RealmItemCost
{
    public string ItemKey { get; set; } = "";
    public int Count { get; set; }
}

public sealed class RealmAncestorAscension
{
    public int GateLevel { get; set; } = 360;
    public int TargetLevel { get; set; } = 361;
    public List<RealmItemCost> Costs { get; set; } = [];
    public List<RealmAncestorPath> Paths { get; set; } = [];
}

public sealed class RealmAncestorPath
{
    public string Key { get; set; } = "";
    public string Label { get; set; } = "";
    public List<string> Aliases { get; set; } = [];
    public string RewardItemKey { get; set; } = "";
    public int RewardCount { get; set; } = 1;
    public string DisplayPrefix { get; set; } = "";
}

public sealed class RealmAncestorGrowth
{
    public long FixedExpPerLevel { get; set; } = 500_000_000;
    public int HpPerLevel { get; set; } = 200;
    public int AttackPerLevel { get; set; } = 100;
    public int DefensePerLevel { get; set; } = 100;
    public int SecondaryPerLevel { get; set; } = 20;
    public int PotentialPerLevel { get; set; } = 20;
}

public sealed class RealmBonusMilestone
{
    public int Level { get; set; }
    public double TotalBonusPercent { get; set; }
}
