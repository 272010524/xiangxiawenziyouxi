using System.ComponentModel.DataAnnotations;

namespace Xiuxian.Game.Content.Models;

public sealed class DomainDefinitionsConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    [Display(Name = "领域列表")]
    public List<DomainDefinitionDef> Domains { get; set; } = [];
    public DomainEconomyDef? Economy { get; set; }
}

public sealed class DomainDefinitionDef
{
    public int Id { get; set; }
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string Summary { get; set; } = "";
}

public sealed class DomainEconomyDef
{
    public int FirstSelectBoundTianjing { get; set; } = 500;
    public bool ChangeFreeOnce { get; set; } = true;
    public int ChangeAgainBoundTianjing { get; set; } = 3000;
    public int MinLevel { get; set; } = 91;
}

public sealed class DomainRestrictionsConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public List<DomainRestrictionDef> Restrictions { get; set; } = [];
}

public sealed class DomainRestrictionDef
{
    public string DomainKey { get; set; } = "";
    public List<string> BlockedVariantRoots { get; set; } = [];
}

public sealed class DomainHeartMethodRequirementsConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public DomainActivationRequirementsDef Activation { get; set; } = new();
    public bool InsufficientSoulAutoCloseDomain { get; set; } = true;
    public bool PriorityOverEquipmentSet { get; set; } = true;
}

public sealed class DomainActivationRequirementsDef
{
    public DomainActivationGateDef DomainLevel1 { get; set; } = new();
    public DomainActivationGateDef DomainLevel2 { get; set; } = new();
}

public sealed class DomainActivationGateDef
{
    public string HeartMethodKey { get; set; } = "";
    public int RequiredLevel { get; set; } = 50;
    public int MinSoulToOpen { get; set; }
    public int SoulPerTurn { get; set; }
}

public sealed class DomainUpgradeProgressionConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public DomainUpgradeTrackDef Tier1 { get; set; } = new();
    public DomainUpgradeTrackDef Tier2 { get; set; } = new();
}

public sealed class DomainUpgradeTrackDef
{
    public string HeartMethodKey { get; set; } = "";
    public string HeartMethodDisplayName { get; set; } = "";
    public int HeartMethodLevelRequired { get; set; } = 50;
    public int MaxSubLevel { get; set; } = 9;
    public string ScrollItemKey { get; set; } = "xinfa_canjuan";
    public string ZhenjieItemKey { get; set; } = "xinfa_zhenjie";
    public List<DomainSubLevelCostDef> SubLevelCosts { get; set; } = [];
    public DomainTrackRewardDef CumulativeRewards { get; set; } = new();
}

public sealed class DomainSubLevelCostDef
{
    public int ToLevel { get; set; }
    public long Insight { get; set; }
    public int SpiritCrystals { get; set; }
    public int Scrolls { get; set; }
    public int Zhenjie { get; set; }
}

public sealed class DomainTrackRewardDef
{
    public long Hp { get; set; }
    public long Attack { get; set; }
    public long Defense { get; set; }
    public int SoulCapBonus { get; set; }
    public int HpPercent { get; set; }
}
