namespace Xiuxian.Game.Content.Models;

public sealed class KunlunHeartMethodExtendedConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public List<KunlunExtendedHeartMethodDef> Methods { get; set; } = [];
}

public sealed class KunlunExtendedHeartMethodDef
{
    public string Key { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public int MaxLevel { get; set; } = 50;
    public int UnlocksDomainLevel { get; set; }
    public KunlunHeartLevelCostDef Level1Upgrade { get; set; } = new();
    public List<KunlunHeartLevelCostDef> LevelCosts { get; set; } = [];
    public KunlunHeartCumulativeStatsDef CumulativeTo50 { get; set; } = new();
}

public sealed class KunlunHeartLevelCostDef
{
    public int ToLevel { get; set; }
    public long Insight { get; set; }
    public int SpiritCrystals { get; set; }
    public int ScrollFragments { get; set; }
    public int Zhenjie { get; set; }
}

public sealed class KunlunHeartCumulativeStatsDef
{
    public long Hp { get; set; }
    public long Attack { get; set; }
    public long Defense { get; set; }
    public int SoulCapBonus { get; set; }
    public int HpPercent { get; set; }
}
