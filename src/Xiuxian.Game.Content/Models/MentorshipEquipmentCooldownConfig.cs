namespace Xiuxian.Game.Content.Models;

public sealed class MentorshipConfigFile
{
    public int MaxDisciples { get; set; } = 3;
    public int GraduateContribution { get; set; } = 500;
    public Dictionary<string, long> GraduateRewards { get; set; } = new();
    public int MasterBonusPercent { get; set; } = 5;
}

public sealed class EquipmentRefineConfigFile
{
    public long RefineStoneCost { get; set; } = 5000;
    public int RefineCrystalCost { get; set; } = 5;
    public long AffixStoneCost { get; set; } = 8000;
    public int AffixCrystalCost { get; set; } = 8;
    public int MaxAffixLevel { get; set; } = 10;
    public int AffixStatPercentPerLevel { get; set; } = 3;
}

public sealed class CooldownsConfigFile
{
    public int MoveMapSeconds { get; set; } = 120;
    public int ExploreSeconds { get; set; } = 300;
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
