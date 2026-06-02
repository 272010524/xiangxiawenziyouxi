using System.ComponentModel.DataAnnotations;

namespace Xiuxian.Game.Content.Models;

public sealed class KunlunTrialRulesConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public int DailyLimit { get; set; } = 3;
    public int ResetHour { get; set; }
    public List<string> MatchModes { get; set; } = [];
    public string DefaultMode { get; set; } = "1v1";
    public List<string> OpenModes { get; set; } = ["1v1"];
    public int BattleDurationSeconds { get; set; } = 480;
    public int KillTarget { get; set; } = 30;
    public int MatchAiFillSeconds { get; set; } = 8;
    public int WinTrialMerit { get; set; } = 10;
    public bool LoseDeduct { get; set; }
    public bool AfkDeductOnly { get; set; } = true;
    public int AfkPenaltyMerit { get; set; } = 20;
    public int AfkNoAttackSeconds { get; set; } = 90;
    public bool AllowAiFill { get; set; } = true;
    public int GlobalAttackIntervalSeconds { get; set; } = 6;
    public int BasicAttackCooldownSeconds { get; set; } = 15;
    public int ReviveSeconds { get; set; } = 6;
    public int MoveSeconds { get; set; } = 6;
    public KunlunTrialFairStatsDef FairStats { get; set; } = new();
    public string? Note { get; set; }
}

public sealed class KunlunTrialFairStatsDef
{
    public long Hp { get; set; } = 10000;
    public long Attack { get; set; } = 1000;
    public long Defense { get; set; } = 500;
    public long Hit { get; set; } = 100;
    public long Dodge { get; set; } = 100;
    public long Crit { get; set; } = 100;
    public long Resilience { get; set; } = 100;
}
