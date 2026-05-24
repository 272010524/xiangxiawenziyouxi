namespace Xiuxian.Game.Content.Models;

public sealed class NascentSoulConfigFile
{
    public int MinPlayerLevel { get; set; } = 91;
    public int DailyExploreLimit { get; set; } = 20;
    public int ExploreCostDivinePower { get; set; } = 5;
    public int MaxDivinePower { get; set; } = 100;
    public long LevelUpCostCultivation { get; set; } = 50000;
    public List<NascentRealmTier> RealmTiers { get; set; } = [];
}

public sealed class NascentRealmTier
{
    public int Tier { get; set; }
    public string Name { get; set; } = "";
    public int Pills { get; set; }
}

public sealed class XianYuanConfigFile
{
    public string UnidentifiedItem { get; set; } = "weijianding_xianyuan";
    public List<XianYuanEntry> Entries { get; set; } = [];
}

public sealed class XianYuanEntry
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Bonus { get; set; } = "";
}
