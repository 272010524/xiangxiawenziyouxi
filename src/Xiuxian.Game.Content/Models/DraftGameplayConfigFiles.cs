using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Xiuxian.Game.Content.Models;

/// <summary>阶段 19+ 草案配置（已可视化编辑，运行时可能未加载）。</summary>

public sealed class EquipmentWashRulesConfigFile
{
    [Display(Name = "结构版本")]
    public int SchemaVersion { get; set; } = 1;
    [Display(Name = "状态")]
    public string Status { get; set; } = "draft";
    [Display(Name = "版本")]
    public int Version { get; set; } = 1;
    [Display(Name = "模块")]
    public string Module { get; set; } = "";
    [Display(Name = "洗练规则")]
    public List<object> WashRules { get; set; } = [];
    [Display(Name = "命令别名")]
    public List<string> AliasCommands { get; set; } = [];
    [Display(Name = "备注")]
    public string? Notes { get; set; }
}

public sealed class EquipmentRefineRulesConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public EquipmentRefineLevelRangeDef RefineLevelRange { get; set; } = new();
    public List<object> RefineRules { get; set; } = [];
    public string? Notes { get; set; }
}

public sealed class EquipmentRefineLevelRangeDef
{
    public int MinLevel { get; set; } = 1;
    public int MaxLevel { get; set; } = 100;
}

public sealed class EquipmentEnchantRulesConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public List<string> QualityTiers { get; set; } = [];
    public List<string> SpecialAffixes { get; set; } = [];
    public List<object> EnchantRules { get; set; } = [];
    public string? Notes { get; set; }
}

public sealed class EquipmentTransferRulesConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public List<object> TransferRules { get; set; } = [];
    public List<object> Consumables { get; set; } = [];
    public string? Notes { get; set; }
}

public sealed class ArtifactForgeRulesConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    [Display(Name = "器胚锻造规则")]
    public List<object> BlankForgeRules { get; set; } = [];
    [Display(Name = "仙器锻造规则")]
    public List<object> ArtifactForgeRules { get; set; } = [];
    public string? Notes { get; set; }
}

public sealed class ArtifactGrowthRulesConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public List<object> GrowthRules { get; set; } = [];
    public List<object> TransferRules { get; set; } = [];
    public string? Notes { get; set; }
}

public sealed class ArtifactSetRulesConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    [Display(Name = "套装名称")]
    public List<string> Sets { get; set; } = [];
    [Display(Name = "件数阈值")]
    public List<int> PieceThresholds { get; set; } = [];
    public List<object> Rules { get; set; } = [];
    public string? Notes { get; set; }
}

public sealed class ArtifactSetEffectsConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public List<object> EffectProfiles { get; set; } = [];
    public List<object> TargetingPolicies { get; set; } = [];
    public string? Notes { get; set; }
}

public sealed class ConquestBeastPoolsConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public List<object> BeastPools { get; set; } = [];
    public string? Notes { get; set; }
}

public sealed class ConquestDropPoolsConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public List<object> DropPools { get; set; } = [];
    public string? Notes { get; set; }
}

public sealed class KunlunCultivationRoomConfigFile
{
    public int Version { get; set; } = 1;
    public string Status { get; set; } = "draft";
    [Display(Name = "说明")]
    public string Description { get; set; } = "";
    [Display(Name = "进入灵晶消耗")]
    public int EntryCrystalCost { get; set; }
    [Display(Name = "每小时灵晶")]
    public int CrystalPerHour { get; set; }
    [Display(Name = "单次最长小时")]
    public int MaxHoursPerSession { get; set; }
    [Display(Name = "最少计费小时")]
    public int MinBillableHours { get; set; } = 1;
    [Display(Name = "修炼室倍率")]
    public double RoomCultivationMultiplier { get; set; }
    [Display(Name = "双人修炼倍率")]
    public double DualCultivationMultiplier { get; set; }
    [Display(Name = "双人需道侣")]
    public bool DualRequiresPartner { get; set; }
    public bool RedNameBlocked { get; set; }
    public bool BaseExpUsesHighestMapRate { get; set; }
    public bool InheritsCaveBonuses { get; set; }
    public Dictionary<string, string> Commands { get; set; } = new();
}

public sealed class KunlunTrialRanksConfigFile
{
    public int Version { get; set; } = 3;
    public string Status { get; set; } = "draft";
    [Display(Name = "说明")]
    public string Description { get; set; } = "";
    [Display(Name = "试炼战功")]
    public KunlunTrialMeritConfig TrialMerit { get; set; } = new();
    [Display(Name = "每日次数")]
    public int DailyAttempts { get; set; }
    [Display(Name = "开放小时(起)")]
    public int DailyOpenHour { get; set; }
    [Display(Name = "开放小时(止)")]
    public int DailyCloseHour { get; set; }
    [Display(Name = "单场最长(分)")]
    public int MatchMaxMinutes { get; set; }
    [Display(Name = "复活秒数")]
    public int ReviveSeconds { get; set; }
    [Display(Name = "移动秒数")]
    public int MoveSeconds { get; set; }
    [Display(Name = "每杀增益%")]
    public int KillBuffPercentPerKill { get; set; }
    [Display(Name = "真传一次性奖励")]
    public KunlunTrialRewardConfig TrueDiscipleOneTimeReward { get; set; } = new();
    [Display(Name = "公平属性模板")]
    public string FairStatsTemplateId { get; set; } = "";
    [Display(Name = "领域列表")]
    public List<KunlunTrialDomainDef> Domains { get; set; } = [];
    [Display(Name = "段位列表")]
    public List<KunlunTrialRankDef> Ranks { get; set; } = [];
    [Display(Name = "构筑选择命令")]
    public string BuildSelectCommand { get; set; } = "";
}

public sealed class KunlunTrialMeritConfig
{
    public string FieldName { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public bool WinAdd { get; set; }
    public bool LoseDeduct { get; set; }
    public bool AfkDeductOnly { get; set; }
    public string? Note { get; set; }
}

public sealed class KunlunTrialRewardConfig
{
    public string GrantType { get; set; } = "";
    public int Amount { get; set; }
}

public sealed class KunlunTrialDomainDef
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public sealed class KunlunTrialRankDef
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int MaxStage { get; set; }
    public int StarsPerStage { get; set; }
}

// --- 阶段 27.0 灵根·领域·道果草案（未加载 GameConfigStore）---

public sealed class SpiritualRootsGameplayConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public string? Note { get; set; }
    public List<object> BaseRoots { get; set; } = [];
    public List<object> VariantRoots { get; set; } = [];
    public object? Rules { get; set; }
}

public sealed class SpiritualRootSkillsConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public List<object> DivineSkills { get; set; } = [];
    public List<object> CommandsDraft { get; set; } = [];
}

public sealed class SpiritualRootRestraintsConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public List<object> WuxingRestraints { get; set; } = [];
    public List<object> VariantRestraints { get; set; } = [];
}

public sealed class SpiritualSkillProgressionConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public object? Proficiency { get; set; }
    public object? Aptitude { get; set; }
    public object? DamageFormula { get; set; }
}

public sealed class SpiritualSkillCostsConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public List<object> Costs { get; set; } = [];
    public object? DomainSoulPerTurn { get; set; }
}

public sealed class DomainDefinitionsConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public List<object> Domains { get; set; } = [];
    public List<object> CommandsDraft { get; set; } = [];
    public object? Economy { get; set; }
}

public sealed class DomainRestrictionsConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public List<object> Restrictions { get; set; } = [];
}

public sealed class DomainEffectsConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public List<object> Effects { get; set; } = [];
    public object? ConstitutionNamingOnly { get; set; }
}

public sealed class DomainHeartMethodRequirementsConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public object? Activation { get; set; }
    public object? SoulPowerPerTurnWhenActive { get; set; }
}

public sealed class KunlunHeartMethodExtendedConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public List<object> Methods { get; set; } = [];
    public string? ExchangeDraft { get; set; }
}

public sealed class DaoFruitPoolsConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public List<object> Drops { get; set; } = [];
}

public sealed class TimeSpacePowersConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public object? Fruits { get; set; }
    public List<object> Passives { get; set; } = [];
}

public sealed class ResourceEnergyRulesConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public object? Stamina { get; set; }
    public object? SpiritPower { get; set; }
    public object? SoulPower { get; set; }
}
