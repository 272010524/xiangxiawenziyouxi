namespace Xiuxian.Game.Content.Models;

public sealed class BattlefieldRanksConfigFile
{
    public int Version { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int EntryMinCombatPower { get; set; } = 100000;
    public List<BattlefieldRankDef> Ranks { get; set; } = [];
}

public sealed class BattlefieldRankDef
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Key { get; set; }
    public List<string> Aliases { get; set; } = [];
    public bool UseStage { get; set; }
    public int MaxStage { get; set; } = 1;
    public int StarsPerStage { get; set; } = 5;
    public bool IsProtectionTier { get; set; }
    public bool StarsFrozen { get; set; }
    public bool WeeklyRewardEligible { get; set; }
    public bool SeasonRewardEligible { get; set; }
    public int SeasonRewardMultiplier { get; set; } = 3;
}

public sealed class BattlefieldRewardsConfigFile
{
    public int Version { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int SeasonRewardDefaultMultiplier { get; set; } = 3;
    public int WeeklyClaimMinRankId { get; set; } = 3;
    public int SeasonClaimMinRankId { get; set; } = 3;
    public int SeasonClaimMinStars { get; set; } = 2;
    public Dictionary<string, BattlefieldRankRewardEntry> RewardsByRankId { get; set; } = new();
}

public sealed class BattlefieldRankRewardEntry
{
    public BattlefieldRewardBundle? Weekly { get; set; }
    public BattlefieldSeasonRewardBundle? Season { get; set; }
}

public class BattlefieldRewardBundle
{
    public int KunlunReputation { get; set; }
    public int BattlefieldMerit { get; set; }
    public int ContractAdvanceStone { get; set; }
}

public sealed class BattlefieldSeasonRewardBundle : BattlefieldRewardBundle
{
    public int InheritRankId { get; set; } = 1;
    public int InheritStage { get; set; } = 1;
    public int InheritStars { get; set; } = 1;
}

public sealed class BattlefieldShopConfigFile
{
    public int Version { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public string Currency { get; set; } = "battlefieldMerit";
    public List<BattlefieldShopEntryDef> Entries { get; set; } = [];
}

public sealed class BattlefieldShopEntryDef
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int CostMerit { get; set; }
    public string RewardType { get; set; } = "";
    public int RewardAmount { get; set; }
    public string? RewardPoolTag { get; set; }
    public int MinRankId { get; set; }
    public string? FailMessage { get; set; }
}

public sealed class BattlefieldRandomPoolsConfigFile
{
    public int Version { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public Dictionary<string, List<string>> Pools { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class BattlefieldRulesConfigFile
{
    public int Version { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int BattleDurationMinutes { get; set; } = 8;
    public int MeritPerPlayerKill { get; set; } = 3;
    public int CompensationWinOrLoseStreak { get; set; } = 5;
    public string CompensationItemKey { get; set; } = "guyongling";
    public int CompensationItemCount { get; set; } = 5;
    public int AfkUnbanCrystalCost { get; set; } = 188;
    public int WeeklyMatchLimit { get; set; } = 70;
}
