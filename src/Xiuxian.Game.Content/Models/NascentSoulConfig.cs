using System.ComponentModel.DataAnnotations;

namespace Xiuxian.Game.Content.Models;

public sealed class NascentSoulConfigFile
{
    [Display(Name = "最低玩家等级")]
    public int MinPlayerLevel { get; set; } = 91;
    [Display(Name = "每日探索上限")]
    public int DailyExploreLimit { get; set; } = 20;
    [Display(Name = "探索消耗神力")]
    public int ExploreCostDivinePower { get; set; } = 5;
    [Display(Name = "神力上限")]
    public int MaxDivinePower { get; set; } = 100;
    [Display(Name = "升级消耗修为")]
    public long LevelUpCostCultivation { get; set; } = 50000;
    [Display(Name = "境界档位")]
    public List<NascentRealmTier> RealmTiers { get; set; } = [];
}

public sealed class NascentRealmTier
{
    [Display(Name = "档位")]
    public int Tier { get; set; }
    [Display(Name = "名称")]
    public string Name { get; set; } = "";
    [Display(Name = "丹药")]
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
