namespace Xiuxian.Game.Content.Models;

public sealed class ZhenwoTowerConfigFile
{
    public int MaxFloor { get; set; } = 1000;
    public int DailySweepLimit { get; set; } = 3;
    public long BaseBossPower { get; set; } = 500;
    public long PowerPerFloor { get; set; } = 120;
    public long RewardCultivationPerFloor { get; set; } = 800;
    public long RewardStonesPerFloor { get; set; } = 300;
    public double SweepRewardRatio { get; set; } = 0.6;
    public List<string> BossNames { get; set; } = [];
}

public sealed class TreasuresConfigFile
{
    public int MaxSlots { get; set; } = 4;
    public int MaxLevel { get; set; } = 20;
    public int BenmingBoundTianJing { get; set; } = 1000;
    public int UpgradeCrystalPerLevel { get; set; } = 50;
    public List<TreasureTemplate> Templates { get; set; } = [];
}

public sealed class TreasureTemplate
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string Tier { get; set; } = "";
    public int Hp { get; set; }
    public int Atk { get; set; }
    public int Def { get; set; }
}

public sealed class KunlunConfigFile
{
    public int MinPlayerLevel { get; set; } = 91;
    public int DonateCrystalsPer100 { get; set; } = 100;
    public int FeathersPer100Crystals { get; set; } = 10;
    public int CultivateEntryCost { get; set; } = 30;
    public int CultivateCrystalPerHour { get; set; } = 30;
    public long CultivateCultivationPerHour { get; set; } = 100000;
    public List<KunlunExchangeItem> Exchange { get; set; } = [];
}

public sealed class KunlunExchangeItem
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Cost { get; set; }
    public string Item { get; set; } = "";
    public int Count { get; set; } = 1;
}
