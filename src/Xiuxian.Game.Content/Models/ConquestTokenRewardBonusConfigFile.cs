namespace Xiuxian.Game.Content.Models;

/// <summary>21D.1 草案；仅注册表，不接入 GameConfigStore 直至客户确认后 active。</summary>
public sealed class ConquestTokenRewardBonusConfigFile
{
    public int SchemaVersion { get; set; } = 2;
    public string Status { get; set; } = "draft";
    public string? CustomerConfirmed { get; set; }
    public string? Mode { get; set; }
    public List<string> AppliesTo { get; set; } = [];
    public List<string> Excluded { get; set; } = [];
    public ConquestTokenRewardBonusExperienceDef? Experience { get; set; }
    public ConquestTokenRewardBonusItemsDef? Items { get; set; }
}

public sealed class ConquestTokenRewardBonusExperienceDef
{
    public string? BasePool { get; set; }
    public double FractionOfBeastLevelExp { get; set; } = 0.01;
    public string? ParticipantShare { get; set; }
    public string? LowLevelScaling { get; set; }
    public ConquestBeastExpRatesDef? Rates { get; set; }
    public double OpenRewardMultiplierCandidate { get; set; } = 0.9;
    public string? Notes { get; set; }
}

public sealed class ConquestTokenRewardBonusItemsDef
{
    public bool DropProbabilityUnchanged { get; set; } = true;
    public bool DropTablePending { get; set; } = true;
}
