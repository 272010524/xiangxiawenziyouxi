namespace Xiuxian.Game.Content.Models;

/// <summary>21D.1 参与式召唤兽草案；仅注册表，不接入 GameConfigStore。</summary>
public sealed class ConquestBeastParticipationRulesConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public ConquestBeastParticipationBattleDef? Battle { get; set; }
    public ConquestBeastParticipationScalingDef? BeastScaling { get; set; }
    public ConquestBeastParticipationExperienceDef? Experience { get; set; }
    public ConquestBeastParticipationItemsDef? Items { get; set; }
}

public sealed class ConquestBeastParticipationBattleDef
{
    public string? ParticipationMode { get; set; }
    public string? ReplacesAutoResolveMvp { get; set; }
    public List<string> DisplayPanel { get; set; } = [];
}

public sealed class ConquestBeastParticipationScalingDef
{
    public string? LevelSource { get; set; }
    public string? Style { get; set; }
    public string? HpMultiplier { get; set; }
    public string? OtherStats { get; set; }
}

public sealed class ConquestBeastParticipationExperienceDef
{
    public string? PoolSource { get; set; }
    public double FractionOfBeastLevelExp { get; set; } = 0.01;
    public string? Distribution { get; set; }
    public string? LowLevelRule { get; set; }
}

public sealed class ConquestBeastParticipationItemsDef
{
    public bool DropTablePending { get; set; } = true;
    public bool ProbabilityUnchangedByTokenLevel { get; set; } = true;
}
