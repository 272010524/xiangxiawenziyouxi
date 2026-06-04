using System.ComponentModel.DataAnnotations;

namespace Xiuxian.Game.Content.Models;

public sealed class ArtifactSetEffectsConfigFile
{
    public int SchemaVersion { get; set; } = 2;
    public string Status { get; set; } = "draft";
    public int Version { get; set; } = 1;
    public string Module { get; set; } = "";
    public string? PhaseGate { get; set; }
    [Display(Name = "套装定义")]
    public List<ArtifactSetEffectDef> Sets { get; set; } = [];
    public string? Notes { get; set; }
}

public sealed class ArtifactSetEffectDef
{
    public string Key { get; set; } = "";
    public string DisplayName { get; set; } = "";
    /// <summary>侧重属性：dodge/hit/crit/resilience/hp/atk/def</summary>
    public string FocusStat { get; set; } = "";
    public List<string> NameMarkers { get; set; } = [];
    public List<ArtifactSetTierBonusDef> Tiers { get; set; } = [];
    public ArtifactSetActivationPassiveDef? ActivationPassive { get; set; }
}

public sealed class ArtifactSetTierBonusDef
{
    public int Pieces { get; set; }
    public int FocusPct { get; set; }
    public int HpPct { get; set; }
    public int AtkPct { get; set; }
    public int DefPct { get; set; }
    public long CombatPowerBonus { get; set; }
}

public sealed class ArtifactSetActivationPassiveDef
{
    public bool EnabledInCombat { get; set; }
    public string? Description { get; set; }
}
