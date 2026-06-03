using System.ComponentModel.DataAnnotations;

namespace Xiuxian.Game.Content.Models;

public sealed class ConquestTokenRulesConfigFile
{
    public int SchemaVersion { get; set; } = 2;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    [Display(Name = "征伐令 itemKey")]
    public string TokenItemKey { get; set; } = "zhengfaling";
    [Display(Name = "雇佣令 itemKey")]
    public string MercenaryItemKey { get; set; } = "guyongling";
    [Display(Name = "天晶单价")]
    public int TianjingPrice { get; set; } = 1200;
    [Display(Name = "每日上限")]
    public int DailyLimit { get; set; } = 300;
    [Display(Name = "重置小时")]
    public int ResetHour { get; set; }
    [Display(Name = "扫荡消耗")]
    public int SweepCostToken { get; set; } = 1;
    [Display(Name = "开启消耗")]
    public int OpenCostToken { get; set; } = 1;
    [Display(Name = "雇佣消耗")]
    public int HireCostToken { get; set; } = 1;
    public bool HireConsumesDailyUse { get; set; } = true;
    public bool MercenaryExpiresAtReset { get; set; } = true;
  public bool MercenaryUseConsumesOwnerDaily { get; set; }
    [Display(Name = "批量扫荡上限")]
    public int MaxBatchSweep { get; set; } = 100;
    public string BaseRewardPoolKey { get; set; } = "conquest_sweep_basic";
    public bool GmBypassTokenAndDailyLimit { get; set; } = true;
    public string? Note { get; set; }
}

public sealed class ConquestSweepRewardsConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public List<ConquestRewardPoolDef> Pools { get; set; } = [];
}

public sealed class ConquestRewardPoolDef
{
    public string PoolKey { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public bool Guaranteed { get; set; } = true;
    public List<ConquestRewardEntryDef> Entries { get; set; } = [];
    public ConquestCultivationRewardDef? Cultivation { get; set; }
}

public sealed class ConquestRewardEntryDef
{
    public string ItemKey { get; set; } = "";
    public int Weight { get; set; } = 1;
    public int MinCount { get; set; } = 1;
    public int MaxCount { get; set; } = 1;
}

public sealed class ConquestCultivationRewardDef
{
    public long Min { get; set; }
    public long Max { get; set; }
}

public sealed class ConquestTokenLevelingConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public string? Note { get; set; }
    public List<ConquestTokenLevelingSegmentDef> Segments { get; set; } = [];
}

public sealed class ConquestTokenLevelingSegmentDef
{
    public int MinPlayerLevel { get; set; }
    public int MaxPlayerLevel { get; set; }
    public int UsesPerLevel { get; set; }
}

public sealed class ConquestBeastRulesConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public string? Note { get; set; }
    public List<string> BeastDisplayNames { get; set; } = [];
    public ConquestBeastBattleRulesDef Battle { get; set; } = new();
    public ConquestBeastScalingDef BeastScaling { get; set; } = new();
    public ConquestBeastRewardRulesDef Rewards { get; set; } = new();
    public List<ConquestRewardPoolDef> Pools { get; set; } = [];
}

public sealed class ConquestBeastBattleRulesDef
{
    public int DurationSeconds { get; set; } = 180;
    public int MaxRounds { get; set; } = 30;
    public int PlayerActionCooldownSeconds { get; set; } = 6;
    public int AutoAttackWhenIdleSeconds { get; set; } = 12;
    public bool FailureConsumesToken { get; set; } = true;
    public bool FailureExtraPenalty { get; set; }
    public bool AutoResolve { get; set; } = true;
    public double PlayerWinPowerRatio { get; set; } = 0.92;
}

public sealed class ConquestBeastScalingDef
{
    public string LevelSource { get; set; } = "playerLevel";
    public double TokenLevelMultiplierPerLevel { get; set; } = 0.03;
    public double BasePowerRatio { get; set; } = 0.88;
    public double BaseHpMultiplier { get; set; } = 8;
    public double BaseAttackMultiplier { get; set; } = 1.2;
    public double BaseDefenseMultiplier { get; set; } = 1;
}

public sealed class ConquestBeastRewardRulesDef
{
    public string PoolKey { get; set; } = "";
    public bool WinRequired { get; set; } = true;
}
