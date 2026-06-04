using System.ComponentModel.DataAnnotations;

namespace Xiuxian.Game.Content.Models;

public sealed class EquipmentRealmsConfigFile
{
    [Display(Name = "状态")]
    public string Status { get; set; } = "draft";
    public List<EquipmentRealmBandDef> RealmBands { get; set; } = [];
    public List<string> Slots { get; set; } = [];
}

public sealed class EquipmentRealmBandDef
{
    public string Key { get; set; } = "";
    public int MinLevel { get; set; }
    public int MaxLevel { get; set; }
    public string DisplayName { get; set; } = "";
    public double StatScale { get; set; } = 1.0;
}

public sealed class EquipmentGradeRatesConfigFile
{
    public string Status { get; set; } = "draft";
    public List<string> Grades { get; set; } = [];
    public List<string> NormalGrades { get; set; } = [];
    public List<EquipmentGradeRateDef> DefaultRates { get; set; } = [];
    public List<string> NormalUniformGrades { get; set; } = [];
    public List<EquipmentRareGradeRateDef> RareGradeRates { get; set; } = [];
    public EquipmentAffixRollConfigDef AffixRoll { get; set; } = new();
}

public sealed class EquipmentRareGradeRateDef
{
    public string Grade { get; set; } = "SS";
    public int Denominator { get; set; } = 50;
    public bool ArtifactOnly { get; set; }
}

public sealed class EquipmentGradeRateDef
{
    public string Grade { get; set; } = "C";
    public double Weight { get; set; }
}

public sealed class EquipmentForgeRulesConfigFile
{
    public string Status { get; set; } = "draft";
    public List<EquipmentForgeRuleDef> ForgeRules { get; set; } = [];
}

public sealed class EquipmentForgeRuleDef
{
    public string RealmBand { get; set; } = "";
    public string Slot { get; set; } = "weapon";
    public Dictionary<string, int> CostItems { get; set; } = new();
    public int EnergyCost { get; set; } = 10;
    public double SuccessRate { get; set; } = 0.85;
    public int ForgeExpGain { get; set; } = 5;
    public string FailPolicy { get; set; } = "keep_materials";
}

public sealed class EquipmentStatCapsConfigFile
{
    public string Status { get; set; } = "draft";
    public List<EquipmentSlotStatDef> SlotPrimary { get; set; } = [];
}

public sealed class EquipmentSlotStatDef
{
    public string Slot { get; set; } = "";
    public string PrimaryStat { get; set; } = "attack";
    public double BaseMultiplier { get; set; } = 1.0;
}

public sealed class EquipmentPowerFormulaConfigFile
{
    public string Status { get; set; } = "draft";
    public double AttackWeight { get; set; } = 1.0;
    public double DefenseWeight { get; set; } = 1.0;
    public double HpWeight { get; set; } = 0.5;
    public double FourDimWeight { get; set; } = 2.0;
    public double PotentialWeight { get; set; } = 6.65;
    public Dictionary<string, double> GradeMultipliers { get; set; } = new();
    public List<EquipmentGradeThresholdDef> GradeThresholds { get; set; } = [];
}

public sealed class EquipmentNamePoolsConfigFile
{
    public string Status { get; set; } = "draft";
    public Dictionary<string, List<string>> PoolsBySlot { get; set; } = new();
}

public sealed class EquipmentNamePoolsByLevelConfigFile
{
    public string Status { get; set; } = "draft";
    public List<EquipmentNamePoolLevelBandDef> Bands { get; set; } = [];
}

public sealed class EquipmentNamePoolLevelBandDef
{
    public int MinLevel { get; set; }
    public int MaxLevel { get; set; }
    public string RealmName { get; set; } = "";
    public Dictionary<string, List<EquipmentNamePoolEntryDef>> Slots { get; set; } = new();
}

public sealed class EquipmentNamePoolEntryDef
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string? SourceName { get; set; }
    public List<string> Aliases { get; set; } = [];
    public string? Notes { get; set; }
}

public sealed class ConquestAncestorSetNamePoolsConfigFile
{
    public string Status { get; set; } = "draft";
    public Dictionary<string, List<EquipmentNamePoolEntryDef>> Slots { get; set; } = new();
}
