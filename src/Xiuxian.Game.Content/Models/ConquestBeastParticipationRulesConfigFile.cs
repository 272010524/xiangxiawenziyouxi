namespace Xiuxian.Game.Content.Models;

public sealed class ConquestBeastParticipationRulesConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public string Module { get; set; } = "";
    public string? PhaseGate { get; set; }
    public ConquestBeastParticipationBattleDef Battle { get; set; } = new();
    public ConquestBeastParticipationScalingDef BeastScaling { get; set; } = new();
    public List<string> BeastDisplayNames { get; set; } = [];
    public ConquestBeastParticipationExperienceDef Experience { get; set; } = new();
    public ConquestBeastParticipationItemsDef Items { get; set; } = new();
}

public sealed class ConquestBeastParticipationBattleDef
{
    public int DurationSeconds { get; set; } = 300;
    public int ReviveCooldownSeconds { get; set; } = 30;
    public string? ParticipationMode { get; set; }
    public bool ReplacesAutoResolveMvp { get; set; }
    public List<string> DisplayPanel { get; set; } = [];
}

public sealed class ConquestBeastParticipationScalingDef
{
    public string? LevelSource { get; set; }
    public int CapLevel { get; set; } = 361;
    public long HpAtLevel1 { get; set; } = 1000;
    public long HpAtCap { get; set; } = 500000;
    public long AttackAtLevel1 { get; set; } = 500;
    public long AttackAtCap { get; set; } = 200000;
    public long DefenseAtLevel1 { get; set; } = 300;
    public long DefenseAtCap { get; set; } = 80000;
}

public sealed class ConquestBeastParticipationExperienceDef
{
    public string? PoolSource { get; set; }
    public double FractionOfLevelExp { get; set; } = 0.01;
    public string? Distribution { get; set; }
    public string? LowLevelRule { get; set; }
    public ConquestBeastExpRatesDef Rates { get; set; } = new();
}

public sealed class ConquestBeastExpRatesDef
{
    public double OpenConquestToken { get; set; } = 0.9;
    public double SweepConquestToken { get; set; } = 1.0;
    public double OpenMercenary { get; set; } = 0.8;
    public double SweepMercenary { get; set; } = 0.9;
}

public sealed class ConquestBeastParticipationItemsDef
{
    public bool DropTablePending { get; set; } = true;
    public bool ProbabilityUnchangedByTokenLevel { get; set; } = true;
    public bool UsePlaceholderPoolFromBeastRules { get; set; } = true;
    public bool RandomAssignAmongParticipants { get; set; } = true;
}
