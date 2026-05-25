using System.ComponentModel.DataAnnotations;

namespace Xiuxian.Game.Content.Models;

public sealed class MentorshipConfigFile
{
    public int MaxDisciples { get; set; } = 3;
    public int GraduateContribution { get; set; } = 500;
    [System.ComponentModel.Browsable(false)]
    public Dictionary<string, long> GraduateRewards { get; set; } = new();
    public int MasterBonusPercent { get; set; } = 5;
}

public sealed class EquipmentRefineConfigFile
{
    [Display(Name = "精炼灵石消耗")]
    public long RefineStoneCost { get; set; } = 5000;
    [Display(Name = "精炼水晶消耗")]
    public int RefineCrystalCost { get; set; } = 5;
    [Display(Name = "洗练灵石消耗")]
    public long AffixStoneCost { get; set; } = 8000;
    [Display(Name = "洗练水晶消耗")]
    public int AffixCrystalCost { get; set; } = 8;
    [Display(Name = "词缀最高等级")]
    public int MaxAffixLevel { get; set; } = 10;
    [Display(Name = "词缀每级属性%")]
    public int AffixStatPercentPerLevel { get; set; } = 3;
}

public sealed class CooldownsConfigFile
{
    [Display(Name = "换图冷却(秒)")]
    public int MoveMapSeconds { get; set; } = 120;
    public int ExploreSeconds { get; set; } = 300;
    public int PetSwitchSeconds { get; set; } = 3600;
    public int FishingSeconds { get; set; } = 60;
    public int LundaoSeconds { get; set; } = 30;
    public int ArenaChallengeSeconds { get; set; } = 15;
    public int RankMatchSeconds { get; set; } = 60;
    public int WildernessPkSeconds { get; set; } = 120;
    public int DuelCommandSeconds { get; set; } = 5;
    public int XianqiMinLevel { get; set; } = 1;
    public int XianqiDisabledAfterLevel { get; set; } = 210;
    public long XianqiDailyCultivationPerLevel { get; set; } = 5000;
    public long XianqiDailyInsightPerLevel { get; set; } = 500;
}

public sealed class NobilityConfigFile
{
    public List<NobilityTierDef> Tiers { get; set; } = [];
}

public sealed class NobilityTierDef
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public long CostBoundTianJing { get; set; }
    public int AfkBonusPercent { get; set; }
}
