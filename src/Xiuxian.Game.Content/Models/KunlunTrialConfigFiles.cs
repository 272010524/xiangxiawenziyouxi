using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Xiuxian.Game.Content.Models;

public sealed class KunlunTrialRulesConfigFile
{
    public int SchemaVersion { get; set; } = 2;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public int DailyLimit { get; set; } = 3;
    public int ResetHour { get; set; }
    public string DeductEntryOn { get; set; } = "battle_start";
    [Display(Name = "已开启模式")]
    public List<string> EnabledModes { get; set; } = ["1V1"];
    public string DefaultMode { get; set; } = "1V1";
    [JsonIgnore]
    [Obsolete("Use EnabledModes")]
    public List<string> OpenModes { get; set; } = [];
    [JsonIgnore]
    [Obsolete("Use EnabledModes")]
    public List<string> MatchModes { get; set; } = [];
    public bool AllowAiFill { get; set; } = true;
    public int MatchAiFillSeconds { get; set; } = 5;
    public int BattleDurationSeconds { get; set; } = 480;
    public int KillTarget { get; set; } = 30;
    public bool ReuseBattlefieldCombatRules { get; set; } = true;
    [JsonPropertyName("globalActionCooldownSeconds")]
    public int GlobalAttackIntervalSeconds { get; set; } = 6;
    [JsonPropertyName("normalAttackCooldownSeconds")]
    public int BasicAttackCooldownSeconds { get; set; } = 15;
    public int ReviveSeconds { get; set; } = 6;
    public int MoveSeconds { get; set; } = 6;
    public KunlunTrialAfkRulesDef Afk { get; set; } = new();
    public KunlunTrialFairStatsDef FairTemplate { get; set; } = new();
    [JsonIgnore]
    public KunlunTrialFairStatsDef FairStats => FairTemplate;
    public KunlunTrialMaxRankRewardDef MaxRankReward { get; set; } = new();
    public KunlunTrialMeritRulesDef TrialMerit { get; set; } = new();
    [JsonIgnore]
    public int AfkNoAttackSeconds => Afk.NoAttackSeconds;
    [JsonIgnore]
    [Obsolete]
    public int WinTrialMerit { get; set; }
    [JsonIgnore]
    [Obsolete]
    public bool LoseDeduct { get; set; }
    [JsonIgnore]
    [Obsolete]
    public bool AfkDeductOnly { get; set; }
    [JsonIgnore]
    [Obsolete]
    public int AfkPenaltyMerit { get; set; }
    public int BanLiftBoundTianjingCost { get; set; } = 100;
    public bool InstantTrialEnabled { get; set; } = true;
    public bool Open24Hours { get; set; } = true;
    public string? Note { get; set; }

    public IReadOnlyList<string> ResolveEnabledModes()
    {
        if (EnabledModes.Count > 0)
            return EnabledModes.Select(NormalizeModeKey).ToList();
        if (OpenModes.Count > 0)
            return OpenModes.Select(NormalizeModeKey).ToList();
        return ["1V1"];
    }

    public static string NormalizeModeKey(string mode)
    {
        var m = mode.Trim().ToUpperInvariant();
        return m switch
        {
            "1" => "1V1",
            "2" => "2V2",
            "3" => "3V3",
            _ => m.Contains("2V2", StringComparison.Ordinal) ? "2V2"
                : m.Contains("3V3", StringComparison.Ordinal) ? "3V3"
                : "1V1"
        };
    }
}

public sealed class KunlunTrialAfkRulesDef
{
    public int NotEnterSeconds { get; set; } = 60;
    public int NoAttackSeconds { get; set; } = 30;
    public int BanDaysFirst { get; set; } = 1;
    public int BanDaysSecond { get; set; } = 7;
    public bool DeductMerit { get; set; }
}

public sealed class KunlunTrialMeritRulesDef
{
    public bool Enabled { get; set; }
    public int WinAdd { get; set; }
    public bool LoseDeduct { get; set; }
    public bool AfkDeduct { get; set; }
}

public sealed class KunlunTrialMaxRankRewardDef
{
    public int RankId { get; set; } = 9;
    public string RankName { get; set; } = "真传弟子";
    public bool OncePerLife { get; set; } = true;
    public List<KunlunTrialRewardItemDef> Items { get; set; } = [];
    public bool FreezeStarsAfterClaimed { get; set; } = true;
}

public sealed class KunlunTrialRewardItemDef
{
    public string ItemKey { get; set; } = "";
    public int Count { get; set; }
}

public sealed class KunlunTrialFairStatsDef
{
    public long Hp { get; set; } = 10000;
    public long Attack { get; set; } = 1000;
    public long Defense { get; set; } = 500;
    public long Hit { get; set; } = 100;
    public long Dodge { get; set; } = 100;
    public long Crit { get; set; } = 100;
    public long Tenacity { get; set; } = 100;
    [JsonIgnore]
    public long Resilience => Tenacity;
}
