using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Xiuxian.Game.Content.Models;

public sealed class CaveConfigFile
{
    [Display(Name = "洞府最高等级")]
    public int MaxCaveLevel { get; set; } = 20;
    [Display(Name = "聚灵阵最高等级")]
    public int MaxSpiritArrayLevel { get; set; } = 20;
    [Display(Name = "洞府每级悟性加成")]
    public double CaveInsightBonusPerLevel { get; set; } = 0.02;
    [Display(Name = "洞府每级修为加成")]
    public double CaveCultBonusPerLevel { get; set; } = 0.01;
    [Display(Name = "阵法每级悟性加成")]
    public double ArrayInsightBonusPerLevel { get; set; } = 0.015;
    [Display(Name = "阵法每级修为加成")]
    public double ArrayCultBonusPerLevel { get; set; } = 0.01;
    [Display(Name = "升级洞府基础灵石")]
    public long UpgradeCaveBaseStones { get; set; } = 8000;
    [Display(Name = "升级洞府每级水晶")]
    public int UpgradeCaveCrystalPerLevel { get; set; } = 2;
    [Display(Name = "升级阵法基础灵石")]
    public long UpgradeArrayBaseStones { get; set; } = 5000;
    [Display(Name = "升级阵法每级水晶")]
    public int UpgradeArrayCrystalPerLevel { get; set; } = 3;
}

public sealed class SpiritVeinsConfigFile
{
    [Display(Name = "最低等级")]
    public int MinLevel { get; set; } = 91;
    [Display(Name = "每日挑战次数")]
    public int DailyAttempts { get; set; } = 4;
    [Display(Name = "争夺开始小时")]
    public int ContestHourStart { get; set; } = 10;
    [Display(Name = "争夺结束小时")]
    public int ContestHourEnd { get; set; } = 22;
    [Display(Name = "灵脉档位列表")]
    public List<SpiritVeinTierDef> Tiers { get; set; } = [];
}

public sealed class SpiritVeinTierDef
{
    [Display(Name = "档位键")]
    [ReadOnly(true)]
    public string Key { get; set; } = "";
    [Display(Name = "档位名称")]
    public string Name { get; set; } = "";
    [Display(Name = "最低等级")]
    public int MinLevel { get; set; }
    [Display(Name = "最高等级")]
    public int MaxLevel { get; set; }
    [Display(Name = "挂机加成%")]
    public int AfkBonusPercent { get; set; }
    [Display(Name = "席位数量")]
    public int Slots { get; set; }
    [Display(Name = "每分钟水晶")]
    public int CrystalPerMinute { get; set; }
    [Display(Name = "守护者战力")]
    public long DefenderPower { get; set; }
}
