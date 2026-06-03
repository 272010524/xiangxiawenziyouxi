namespace Xiuxian.Game.Content.Models;

public sealed class RunRingBoxesConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "active";
    public List<RunRingBoxDef> Boxes { get; set; } = [];
    public List<RunRingBoxRewardPoolDef> Pools { get; set; } = [];
    public RunRingHongmengXianqiConfig HongmengXianqi { get; set; } = new();
}

public sealed class RunRingBoxDef
{
    public string BoxKey { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public int? WeeklyOpenLimit { get; set; }
    public int? GuaranteeEvery { get; set; }
    public string? GuaranteeItemKey { get; set; }
    public string RewardPoolKey { get; set; } = "";
}

public sealed class RunRingBoxRewardPoolDef
{
    public string PoolKey { get; set; } = "";
    public List<RunRingBoxRewardEntryDef> Entries { get; set; } = [];
}

public sealed class RunRingBoxRewardEntryDef
{
    public string RewardType { get; set; } = RunRingBoxRewardTypes.Item;
    public string ItemKey { get; set; } = "";
    public string? LifeSkillKey { get; set; }
    public int Weight { get; set; } = 1;
    public int MinCount { get; set; } = 1;
    public int MaxCount { get; set; } = 1;
}

public sealed class RunRingHongmengXianqiConfig
{
    public string ItemKey { get; set; } = "hongmeng_xianqi";
    public int DailyUseLimit { get; set; } = 1;
    public List<RunRingXianqiExpTierDef> ExpPercentByLevel { get; set; } = [];
}

public sealed class RunRingXianqiExpTierDef
{
    public int MinLevel { get; set; }
    public int MaxLevel { get; set; } = int.MaxValue;
    public double Percent { get; set; }
}

public static class RunRingBoxRewardTypes
{
    public const string Item = "item";
    public const string SpiritualSkillExp = "spiritual_skill_exp";
    public const string LifeSkillExp = "life_skill_exp";

    public static readonly HashSet<string> ForbiddenRewardTypes =
    [
        "domain_skill_book",
        "divine_skill_book",
        "god_skill_book",
        "dao_fruit_skill_book",
        "domain_skill",
        "divine_skill",
    ];
}
