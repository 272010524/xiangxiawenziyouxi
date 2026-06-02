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
    public int EntryMinCombatPower { get; set; } = 100000;
    public int BattleDurationMinutes { get; set; } = 8;
    public int MeritPerPlayerKill { get; set; } = 3;
    public int WeeklyMatchLimit { get; set; } = 70;
    public string WeeklyResetDayOfWeek { get; set; } = "Monday";
    public int WeeklyResetHour { get; set; }
    public string WeeklyEntryDeductOn { get; set; } = "firstMoveBattlefield";
    public int TeamMaxSize { get; set; } = 3;
    public bool MatchPowerProximity { get; set; } = true;
    public BattlefieldScheduleConfig Schedule { get; set; } = new();
    public BattlefieldCompensationRulesConfig Compensation { get; set; } = new();
    public BattlefieldAfkRulesConfig Afk { get; set; } = new();
    public BattlefieldAiRulesConfig Ai { get; set; } = new();
    public BattlefieldCombatRulesConfig Combat { get; set; } = new();

    public int CompensationWinOrLoseStreak => Compensation.WinOrLoseStreak;
    public string CompensationItemKey => Compensation.ItemKey;
    public int CompensationItemCount => Compensation.ItemCount;
    public int AfkUnbanCrystalCost => Afk.UnbanCrystalCost;
}

public sealed class BattlefieldCombatRulesConfig
{
    public int MatchDurationMinutes { get; set; } = 8;
    public int KillMerit { get; set; } = 3;
    public int FailureBaseMerit { get; set; }
    public int WinMeritLow { get; set; } = 150;
    public int WinMeritHigh { get; set; } = 200;
    public int WinMeritMinRankIdForHigh { get; set; } = 12;
    public int GlobalAttackIntervalSeconds { get; set; } = 6;
    public int BasicAttackCooldownSeconds { get; set; } = 15;
    public int MoveDurationSeconds { get; set; } = 6;
    public int ReviveDurationSeconds { get; set; } = 6;
    public int ReviveInvincibleSeconds { get; set; } = 10;
    public int AfkNoEnterSeconds { get; set; } = 60;
    public int AfkNoAttackSeconds { get; set; } = 30;
    public double TopMvpDamageShare { get; set; } = 0.70;
    public int MaxStarsGainPerBattle { get; set; } = 3;
    public int WinKillLimit { get; set; } = 30;
    public int MvpStreakRequired { get; set; } = 3;
    public double BasicAttackMultiplier { get; set; } = 1.0;
    public double ElementalRootSkill1Multiplier { get; set; } = 1.10;
    public double MutatedRootSkill1Multiplier { get; set; } = 1.20;
    public double Skill2Multiplier { get; set; } = 1.30;
    public double MidDivineSkillMultiplier { get; set; } = 1.40;
    public double HighDivineSkillMultiplier { get; set; } = 1.50;
    public Dictionary<string, string> SkillMultiplierTypes { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public BattlefieldReportDispatchConfig ReportDispatch { get; set; } = new();
}

public sealed class BattlefieldReportDispatchConfig
{
    public int MaxRetryCount { get; set; } = 3;
    public int RetryIntervalSeconds { get; set; } = 30;
}

public sealed class BattlefieldScheduleConfig
{
    public string TimeZoneId { get; set; } = "China Standard Time";
    public int DailyOpenHour { get; set; } = 10;
    public int DailyCloseHour { get; set; } = 22;
    public int SlotIntervalMinutes { get; set; } = 15;
    /// <summary>每日开放后首场开战距开放时刻的分钟数（默认 15 → 10:00 开放首场 10:15）。</summary>
    public int FirstBattleMinutesAfterOpen { get; set; } = 15;
    public int RegistrationMinutesBeforeStart { get; set; } = 15;
    public int RegistrationCloseMinutesBeforeStart { get; set; } = 2;
    public int LockBeforeStartMinutes { get; set; } = 3;
    public int OwnTeamVisibleBeforeStartMinutes { get; set; } = 3;
    public int EnemyTeamVisibleBeforeStartMinutes { get; set; } = 2;
    public int MoveBeforeStartMinutes { get; set; } = 1;
    public int AutoEnterBeforeStartMinutes { get; set; } = 1;
}

public sealed class BattlefieldCompensationRulesConfig
{
    public int WinOrLoseStreak { get; set; } = 5;
    public string ItemKey { get; set; } = "guyongling";
    public int ItemCount { get; set; } = 5;
    public int DailyClaimLimit { get; set; } = 1;
    public bool ClearStreakOnClaim { get; set; } = true;
    public bool CannotReclaimSameDayAfterNewStreak { get; set; } = true;
}

public sealed class BattlefieldAfkRulesConfig
{
    public int EnterTimeoutSeconds { get; set; } = 60;
    public int NoAttackTimeoutSeconds { get; set; } = 30;
    public bool AiTakeover { get; set; } = true;
    public int UnbanCrystalCost { get; set; } = 188;
    public int UnbanMonthlyLimit { get; set; } = 1;
    public List<BattlefieldAfkPenaltyDef> Penalties { get; set; } = [];
}

public sealed class BattlefieldAfkPenaltyDef
{
    public int StrikeCount { get; set; }
    public int ExtraMeritPenalty { get; set; }
    public int BanDays { get; set; }
}

public sealed class BattlefieldAiRulesConfig
{
    public bool Enabled { get; set; } = true;
    public int PowerVariancePercent { get; set; } = 10;
    public int WinStreakHarderAt { get; set; } = 3;
    public int LoseStreakEasierAt { get; set; } = 4;
    public Dictionary<string, double> RankDifficultyScale { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}
