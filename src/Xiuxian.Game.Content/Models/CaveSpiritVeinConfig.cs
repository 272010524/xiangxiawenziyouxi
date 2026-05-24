namespace Xiuxian.Game.Content.Models;

public sealed class CaveConfigFile
{
    public int MaxCaveLevel { get; set; } = 20;
    public int MaxSpiritArrayLevel { get; set; } = 20;
    public double CaveInsightBonusPerLevel { get; set; } = 0.02;
    public double CaveCultBonusPerLevel { get; set; } = 0.01;
    public double ArrayInsightBonusPerLevel { get; set; } = 0.015;
    public double ArrayCultBonusPerLevel { get; set; } = 0.01;
    public long UpgradeCaveBaseStones { get; set; } = 8000;
    public int UpgradeCaveCrystalPerLevel { get; set; } = 2;
    public long UpgradeArrayBaseStones { get; set; } = 5000;
    public int UpgradeArrayCrystalPerLevel { get; set; } = 3;
}

public sealed class SpiritVeinsConfigFile
{
    public int MinLevel { get; set; } = 91;
    public int DailyAttempts { get; set; } = 4;
    public int ContestHourStart { get; set; } = 10;
    public int ContestHourEnd { get; set; } = 22;
    public List<SpiritVeinTierDef> Tiers { get; set; } = [];
}

public sealed class SpiritVeinTierDef
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public int MinLevel { get; set; }
    public int MaxLevel { get; set; }
    public int AfkBonusPercent { get; set; }
    public int Slots { get; set; }
    public int CrystalPerMinute { get; set; }
    public long DefenderPower { get; set; }
}
