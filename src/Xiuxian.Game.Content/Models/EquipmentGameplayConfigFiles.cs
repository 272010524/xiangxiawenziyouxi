namespace Xiuxian.Game.Content.Models;

public sealed class EquipmentWashRulesConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public string WashStoneItemKey { get; set; } = "xilian_shi";
    public List<EquipmentWashCostTierDef> CostTiers { get; set; } = [];
    public int ExtraCostPerTenWashes { get; set; } = 2;
    public List<string> AliasCommands { get; set; } = [];
}

public sealed class EquipmentWashCostTierDef
{
    public string TierKey { get; set; } = "normal";
    public int BaseCost { get; set; } = 2;
    public int PerNamingLevel { get; set; } = 2;
}

public sealed class EquipmentRefineRulesConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public EquipmentRefineLevelRangeDef RefineLevelRange { get; set; } = new();
    public int MaxLevelBonusAttack { get; set; } = 550;
    public int MaxLevelBonusDefense { get; set; } = 550;
    public int MaxLevelBonusHp { get; set; } = 1100;
    public List<EquipmentSmeltYieldDef> SmeltYields { get; set; } = [];
    public List<EquipmentRefineExpStepDef> ExpPerLevel { get; set; } = [];
}

public sealed class EquipmentSmeltYieldDef
{
    public string TierKey { get; set; } = "normal";
    public int Exp { get; set; } = 2;
}

public sealed class EquipmentRefineExpStepDef
{
    public int Level { get; set; }
    public int ExpToNext { get; set; }
}

public sealed class EquipmentEnchantRulesConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public List<EquipmentEnchantTierDef> Tiers { get; set; } = [];
    public List<EquipmentEnchantQualityRateDef> QualityRates { get; set; } = [];
    public int SpecialAttrDenominator { get; set; } = 200;
    public List<EquipmentEnchantSpecialDef> SpecialAttrs { get; set; } = [];
}

public sealed class EquipmentEnchantTierDef
{
    public string Key { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string ScrollItemKey { get; set; } = "";
    public bool ArtifactOnly { get; set; }
    public int MinTier { get; set; }
    public int MaxTier { get; set; }
    public int FlatAttack { get; set; }
    public int FlatDefense { get; set; }
    public int FlatHp { get; set; }
}

public sealed class EquipmentEnchantQualityRateDef
{
    public string Quality { get; set; } = "lower";
    public int Weight { get; set; }
}

public sealed class EquipmentEnchantSpecialDef
{
    public string Key { get; set; } = "";
    public string Display { get; set; } = "";
    public double Value { get; set; }
}

public sealed class EquipmentTransferRulesConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public string ScrollItemKey { get; set; } = "yiling_fu";
    public int ArtifactScrollCost { get; set; } = 10;
    public int NormalScrollCost { get; set; } = 10;
    public double SuccessRate { get; set; } = 1.0;
}

public sealed class EquipmentAffixRollConfigDef
{
    public int OnlyOneSecondaryDenominator { get; set; } = 50;
    public double ThirdAffixArtifactProbability { get; set; } = 0.05;
    public int FourthAffixGivenThirdDenominator { get; set; } = 10000;
    public int FourDimWeightPercent { get; set; } = 65;
}

public sealed class EquipmentGradeThresholdDef
{
    public string Grade { get; set; } = "C";
    public double MinCapRatio { get; set; }
}
