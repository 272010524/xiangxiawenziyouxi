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
    public int MinLevel { get; set; }
    public Dictionary<string, long> Rewards { get; set; } = new();
}

public sealed class RunRingConfigFile
{
    public int WeeklyMaxRuns { get; set; } = 3;
    public int RingsPerRun { get; set; } = 100;
    public List<double> RewardDecay { get; set; } = [1, 0.5, 0.2];
    public int FreeSkipsPerRun { get; set; } = 1;
    public long PaidSkipTianJing { get; set; } = 50;
    public List<RunRingRewardSample> RingRewardSamples { get; set; } = [];
    public List<RunRingMilestone> Milestones { get; set; } = [];
    public List<RunRingTaskDef> TaskPool { get; set; } = [];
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
    public string Desc { get; set; } = "";
}
