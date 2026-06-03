namespace Xiuxian.Game.Content.Models;

public sealed class DungeonsConfigFile
{
    public int DailyLimit { get; set; } = 2;
    public string TokenItem { get; set; } = "fubenlingpai";
    public List<DungeonDef> Dungeons { get; set; } = [];
}

public sealed class DungeonDef
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public long BossPower { get; set; }
    public long SweepPower { get; set; }
    public int MinLevel { get; set; }
    public int TokenCost { get; set; } = 1;
    public string DropText { get; set; } = "";
    public string BossName { get; set; } = "";
    public int BossCount { get; set; } = 1;
    public List<string> Skills { get; set; } = [];
    public double SkillPowerBonus { get; set; } = 1.0;
    public bool Completed { get; set; } = true;
    public Dictionary<string, long> Rewards { get; set; } = new();
}

public sealed class RunRingConfigFile
{
    public int MinPlayerLevel { get; set; } = 91;
    public int WeeklyResetChances { get; set; } = 1;
    public bool ResetChanceCarriesOver { get; set; }
    public string RewardCurveMode { get; set; } = "level_percent";
    public RunRingHundredRingLingshiConfig HundredRingLingshi { get; set; } = new();
    public long Level361PlusCultivationPerHundred { get; set; } = 100_000_000;
    public List<RunRingExpPercentTier> HundredRingExpPercentTiers { get; set; } = [];
    public int WeeklyMaxRuns { get; set; } = 3;
    public int RingsPerRun { get; set; } = 100;
    public List<double> RewardDecay { get; set; } = [1, 0.5, 0.2];
    public int FreeSkipsPerRun { get; set; } = 1;
    public long PaidSkipTianJing { get; set; } = 50;
    public List<RunRingRewardSample> RingRewardSamples { get; set; } = [];
    public List<RunRingMilestone> Milestones { get; set; } = [];
    public List<RunRingTaskDef> TaskPool { get; set; } = [];
    public List<RunRingMaterialZone> MaterialZones { get; set; } = [];
    /// <summary>按玩家等级提升某类任务被抽中的权重（如 91 级偏探索/讨伐）。</summary>
    public List<RunRingLevelWeightTier> LevelWeightTiers { get; set; } = [];
}

public sealed class RunRingLevelWeightTier
{
    public int MinPlayerLevel { get; set; }
    public Dictionary<string, int> TypeWeights { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class RunRingMaterialZone
{
    public int MinLevel { get; set; }
    public int MaxLevel { get; set; } = 9999;
    public string Name { get; set; } = "";
    public string Hint { get; set; } = "";
}

public sealed class RunRingHundredRingLingshiConfig
{
    public long Level91 { get; set; } = 2_000_000;
    public long Level360 { get; set; } = 20_000_000;
    public long Level361Plus { get; set; } = 20_000_000;
}

public sealed class RunRingExpPercentTier
{
    public int MinLevel { get; set; }
    public int MaxLevel { get; set; } = 9999;
    public int PercentOfLevelExp { get; set; }
}

public sealed class RunRingRewardSample
{
    public int Ring { get; set; }
    public long Cultivation { get; set; }
    public long SpiritStones { get; set; }
}

public sealed class RunRingMilestone
{
    public int Ring { get; set; }
    public string Item { get; set; } = "";
    public int Count { get; set; }
}

public sealed class RunRingTaskDef
{
    public string Type { get; set; } = "";
    public string? Item { get; set; }
    public int Count { get; set; }
    public int Minutes { get; set; }
    public int MinLevel { get; set; }
    public int MaxLevel { get; set; }
    public string Skill { get; set; } = "";
    public int TargetLevel { get; set; }
    public string Desc { get; set; } = "";
    public string Client { get; set; } = "";
    public string Story { get; set; } = "";
}
