namespace Xiuxian.Game.Content.Models;

public sealed class ResourceEnergyRulesConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public SoulPowerRulesDef SoulPower { get; set; } = new();
    public SpiritPowerRulesDef SpiritPower { get; set; } = new();
}

public sealed class SoulPowerRulesDef
{
    public int RegenIntervalSeconds { get; set; } = 6;
    public int RegenPerTick { get; set; } = 10;
    public int Initial { get; set; } = 500;
    public int PerLevelFrom91 { get; set; } = 10;
    public int Cap { get; set; } = 15_000;
    public bool InsufficientAutoCloseDomain { get; set; } = true;
}

public sealed class SpiritPowerRulesDef
{
    public int RegenIntervalSeconds { get; set; } = 6;
    public int RegenPerTick { get; set; } = 10;
    public int Initial { get; set; } = 500;
    public int PerLevelFrom1 { get; set; } = 10;
    public int Cap { get; set; } = 10_000;
}
