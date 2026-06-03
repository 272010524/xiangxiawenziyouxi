namespace Xiuxian.Game.Content.Models;

public sealed class RunRingTaskQuotasConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "active";
    public int RingsPerPlan { get; set; } = 100;
    public List<string> RequiredCategoriesPer100Rings { get; set; } = [];
    public Dictionary<string, RunRingQuotaLimitDef> Per100RingLimits { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public List<RunRingFlowersTianjingTierDef> FlowersAndBoundTianjingByPlayerLevel { get; set; } = [];
    public RunRingEquipmentTaskRulesDef EquipmentTaskRules { get; set; } = new();
}

public sealed class RunRingQuotaLimitDef
{
    public int Min { get; set; }
    public int Max { get; set; }
}

public sealed class RunRingFlowersTianjingTierDef
{
    public int MinLevel { get; set; }
    public int MaxLevel { get; set; } = int.MaxValue;
    public int TotalOccurrencesMin { get; set; }
    public int TotalOccurrencesMax { get; set; }
}

public sealed class RunRingEquipmentTaskRulesDef
{
    public int MaxPer100Rings { get; set; } = 5;
    public int ForcedLowerRealmLevelsBelow { get; set; } = 6;
}
