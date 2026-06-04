using System.Text.Json.Serialization;

namespace Xiuxian.Game.Content.Models;

public sealed class DomainEffectsConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public bool PriorityOverEquipmentSet { get; set; } = true;
    public List<DomainEffectDef> Effects { get; set; } = [];
}

public sealed class DomainEffectDef
{
    public string DomainKey { get; set; } = "";
    public DomainPassiveEffectDef? PassiveL1 { get; set; }
    public DomainActiveEffectDef? ActiveL1 { get; set; }
    public DomainActiveEffectDef? ActiveL2 { get; set; }
    public bool MarkPerTurn { get; set; }
    [JsonPropertyName("weaponRestriction")]
    public string? WeaponRestriction { get; set; }
}

public sealed class DomainPassiveEffectDef
{
    public int HpPercent { get; set; }
    public int AgilityPercent { get; set; }
    public int SoulCapBonus { get; set; }
    public int SpiritCapBonus { get; set; }
}

public sealed class DomainActiveEffectDef
{
    public int AttackPercent { get; set; }
    public int CritPercent { get; set; }
    public int DodgePercent { get; set; }
    public int DamageReductionPercent { get; set; }
    public int SkillDamagePercent { get; set; }
    public int OnAttackStatGrowthPercent { get; set; }
    public int DrainEnemyCurrentHpPerTurnPercent { get; set; }
    public int IllusionAttackAllyPercent { get; set; }
    public bool ElseNullifyAttack { get; set; }
    public int ControlImmunePercent { get; set; }
}
