using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Xiuxian.Game.Content.Models;

public sealed class SpiritualRootsGameplayConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public string? PhaseGate { get; set; }
    [Display(Name = "灵根定义")]
    public List<SpiritualRootDef> Roots { get; set; } = [];
    [Display(Name = "规则")]
    public SpiritualRootRulesDef Rules { get; set; } = new();
}

public sealed class SpiritualRootDef
{
    [Display(Name = "灵根ID")]
    public string RootId { get; set; } = "";
    [Display(Name = "类型")]
    public string Type { get; set; } = "";
    [Display(Name = "显示名")]
    public string DisplayName { get; set; } = "";
    [Display(Name = "解锁等级")]
    public int UnlockLevel { get; set; } = 1;
}

public sealed class SpiritualRootRulesDef
{
    public int VariantSelectLevel { get; set; } = 91;
    public bool VariantCoversBase { get; set; } = true;
    public bool HideBaseWhenVariant { get; set; } = true;
}

public sealed class SpiritualRootSkillsConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public string? PhaseGate { get; set; }
    [Display(Name = "技能列表")]
    public List<SpiritualRootSkillDef> Skills { get; set; } = [];
    [Display(Name = "神技")]
    public SpiritualDivineSkillsDef? DivineSkills { get; set; }
}

public sealed class SpiritualRootSkillDef
{
    public string SkillKey { get; set; } = "";
    public string RootId { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public int UnlockLevel { get; set; }
    public int BaseDamagePercent { get; set; }
    public string CostKey { get; set; } = "";
}

public sealed class SpiritualDivineSkillsDef
{
    public SpiritualDivineTierDef? MidTier { get; set; }
    public SpiritualDivineTierDef? HighTier { get; set; }
}

public sealed class SpiritualDivineTierDef
{
    public int BaseDamagePercent { get; set; }
    public string CostKey { get; set; } = "";
    public List<string> Names { get; set; } = [];
    public Dictionary<string, string?> ByConstitution { get; set; } = new();
}

public sealed class SpiritualRootRestraintsConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public string? PhaseGate { get; set; }
    public SpiritualRestraintLayerDef FiveElement { get; set; } = new();
    public SpiritualRestraintLayerDef Variant { get; set; } = new();
}

public sealed class SpiritualRestraintLayerDef
{
    public string Layer { get; set; } = "";
    public int Percent { get; set; }
    public bool AppliesToNormalAttack { get; set; } = true;
    public bool AppliesToSkills { get; set; } = true;
    public List<SpiritualRestraintChainDef> Chain { get; set; } = [];
}

public sealed class SpiritualRestraintChainDef
{
    public string Attacker { get; set; } = "";
    public string Defender { get; set; } = "";
}

public sealed class SpiritualSkillProgressionConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public string? PhaseGate { get; set; }
    public string? Formula { get; set; }
    public SpiritualProficiencyDef Proficiency { get; set; } = new();
    public SpiritualAptitudeDef Aptitude { get; set; } = new();
}

public sealed class SpiritualProficiencyDef
{
    public int MaxLevel { get; set; } = 10;
    public int ExpPerLevelIncrement { get; set; } = 20000;
    public List<int> ExpByLevel { get; set; } = [];
    public int MaxBonusPercent { get; set; } = 10;
    public bool SeparateFromAptitude { get; set; } = true;
}

public sealed class SpiritualAptitudeDef
{
    public int Initial { get; set; }
    public int MaxPoints { get; set; } = 100;
    public int BonusPer10PointsPercent { get; set; } = 1;
    public string? SourcePending { get; set; }
    public string? Phase27A { get; set; }
}

public sealed class SpiritualSkillCostsConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public string? PhaseGate { get; set; }
    public SpiritualSpiritPowerCostDef SpiritPowerCost { get; set; } = new();
    public SpiritualDomainSoulRulesDef? DomainSoulRules { get; set; }
}

public sealed class SpiritualSpiritPowerCostDef
{
    public int ElementBaseSkill { get; set; } = 500;
    public int VariantPrimarySkill { get; set; } = 800;
    public int DivineLowTier { get; set; } = 1200;
    public int DivineMidTier { get; set; } = 1500;
    public int DivineHighTier { get; set; } = 2000;
}

public sealed class SpiritualDomainSoulRulesDef
{
    public Dictionary<string, int>? SoulPerTurnWhenExpanded { get; set; }
    public bool SoulSkillsNoExtraCostWhenDomainActive { get; set; } = true;
    public SpiritualInsufficientResourceDef? InsufficientSpiritPower { get; set; }
    public SpiritualInsufficientResourceDef? InsufficientSoulPower { get; set; }
}

public sealed class SpiritualInsufficientResourceDef
{
    public bool FailSkill { get; set; }
    public bool NoDamageSettlement { get; set; }
    public bool AutoCloseDomain { get; set; }
    public string MessageTemplate { get; set; } = "";
}
