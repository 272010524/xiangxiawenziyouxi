namespace Xiuxian.Game.Content.Models;

public sealed class GuildConfigFile
{
    public int CreateCostCrystals { get; set; } = 2000;
    public int CreateCostBoundTianJing { get; set; } = 200;
    public int DonateCrystalsPer100 { get; set; } = 100;
    public int ContributionPer100Crystals { get; set; } = 10;
    public int MeritPer100Crystals { get; set; } = 1;
    public int BaseMaxMembers { get; set; } = 5;
    public int MembersPerLevel { get; set; } = 5;
    public int MaxLevel { get; set; } = 10;
    public List<string> LevelNames { get; set; } = [];
    public List<int> MeritThresholds { get; set; } = [];
}

public sealed class DailyTasksConfigFile
{
    public int PointsPerTask { get; set; } = 10;
    public List<DailyMilestone> Milestones { get; set; } = [];
    public List<DailyTaskDef> Tasks { get; set; } = [];
}

public sealed class DailyMilestone
{
    public int Points { get; set; }
    public long Cultivation { get; set; }
    public long SpiritStones { get; set; }
    public string? Chest { get; set; }
    public int RankPoints { get; set; }
}

public sealed class DailyTaskDef
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public int MaxCount { get; set; } = 1;
    public int PointsEach { get; set; } = 10;
}

public sealed class LundaoConfigFile
{
    public int MaxAttemptsPerDay { get; set; } = 6;
    public int OpponentsPerMatch { get; set; } = 4;
    public long WinCultivationBase { get; set; } = 3000;
    public long WinStonesBase { get; set; } = 1500;
    public long LoseCultivationBase { get; set; } = 500;
}
