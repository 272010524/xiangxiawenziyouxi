namespace Xiuxian.Game.Content.Models;

public sealed class ArtifactForgeRulesConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public string BlankItemKey { get; set; } = "xianqi_qipei";
    public string QilingItemKey { get; set; } = "xianqi_qiling";
    public string BenyuanItemKey { get; set; } = "xianqi_benyuan";
    public int BlankMaterialCount { get; set; } = 3;
    public string MinMaterialGrade { get; set; } = "S";
    public bool RequireSameRealmBand { get; set; } = true;
    public double BaseSuccessPercent { get; set; } = 10;
    public double MaxSuccessPercent { get; set; } = 75;
    public double ForgeLevelBonusPercent { get; set; } = 0.65;
    public double ForgeEnhanceBonusPercentPerLevel { get; set; } = 0.1;
    public double TianjieCauldronBonusPercent { get; set; } = 5;
    public string TianjieCauldronItemKey { get; set; } = "tianjie_forge_ding";
    public ArtifactAffixRollDef ArtifactAffix { get; set; } = new();
    public List<ArtifactForgeRuleDef> ArtifactForgeRules { get; set; } = [];
    public List<ArtifactSetForgeRuleDef> SetForgeRules { get; set; } = [];
}

public sealed class EquipmentSetReforgeRulesConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public string MinGrade { get; set; } = "SSS";
    public bool RequireEquipped { get; set; } = true;
    public bool RequireArtifact { get; set; } = true;
    public int RandomReforgeHammerCost { get; set; } = 3;
    public int TargetedReforgeHammerCost { get; set; } = 5;
    public string HammerItemKey { get; set; } = "set_reforge_hammer";
}

public sealed class ArtifactAffixRollDef
{
    public bool ExMandatoryThirdAffix { get; set; } = true;
    public int ThirdAffixDenominator { get; set; } = 1000;
    public int FourthAffixGivenThirdDenominator { get; set; } = 1000;
}

public sealed class ArtifactForgeRuleDef
{
    public string RealmBand { get; set; } = "";
    public string DisplayRealm { get; set; } = "";
    public int EnergyCost { get; set; } = 30;
    public int BlankCost { get; set; } = 1;
    public int QilingCost { get; set; } = 1;
    public double StatScale { get; set; } = 2.0;
}

public sealed class ArtifactSetForgeRuleDef
{
    public string RealmBand { get; set; } = "";
    public int BenyuanCost { get; set; } = 1;
    public int EnergyCost { get; set; } = 40;
}

public sealed class ArtifactGrowthRulesConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int MaxGrowthLevel { get; set; } = 5;
    public List<int> FeedCountPerLevel { get; set; } = [10, 20, 30, 40, 50];
    public int TransferCrystalCost { get; set; } = 100;
    public ArtifactGrowthStatDef WeaponBracelet { get; set; } = new() { Attack = 600 };
    public ArtifactGrowthStatDef ClothesShoes { get; set; } = new() { Defense = 600 };
    public ArtifactGrowthStatDef HatBelt { get; set; } = new() { Hp = 1200 };
}

public sealed class ArtifactGrowthStatDef
{
    public int Attack { get; set; }
    public int Defense { get; set; }
    public int Hp { get; set; }
}
