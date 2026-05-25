using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Xiuxian.Game.Content.Models;

public sealed class HeavenlyCourtConfigFile
{
    [Browsable(false)]
    public int Version { get; set; } = 1;
    [Display(Name = "最低宗门等级")]
    public int MinGuildLevel { get; set; } = 8;
    [Display(Name = "报名绑定天晶")]
    public long RegisterCostBoundTianJing { get; set; } = 200;
    [Display(Name = "战争号角物品键")]
    public string HornItemKey { get; set; } = "zhanzheng_haojiao";
    [Display(Name = "开战星期(0=日)")]
    public int BattleDayOfWeek { get; set; } = 6;
    [Display(Name = "开战小时")]
    public int BattleStartHour { get; set; } = 21;
    [Display(Name = "战斗时长(分)")]
    public int BattleDurationMinutes { get; set; } = 60;
    [Display(Name = "重置星期")]
    public int ResetDayOfWeek { get; set; } = 6;
    [Display(Name = "重置小时")]
    public int ResetHour { get; set; } = 19;
    [Display(Name = "死亡冷却(秒)")]
    public int DeathCooldownSeconds { get; set; } = 60;
    [Display(Name = "掉落基础概率")]
    public double LootChanceBase { get; set; } = 0.02;
    [Display(Name = "掉落上限概率")]
    public double LootChanceMax { get; set; } = 0.05;
    [Display(Name = "胜者称号键")]
    public string WinnerTitleKey { get; set; } = "renzu_zhizhu";
    [Display(Name = "称号持续小时")]
    public int WinnerTitleHours { get; set; } = 2;
    [Display(Name = "占领者税水晶池")]
    public long OccupierTaxCrystalPool { get; set; } = 50000;
    [Display(Name = "税分成百分比")]
    public int OccupierTaxSharePct { get; set; } = 10;
    [Display(Name = "成员修为奖励")]
    public long MemberCultivationReward { get; set; } = 8000;
    [Display(Name = "五尊神将")]
    public List<HeavenlyBossDef> Bosses { get; set; } = [];
    [Display(Name = "Boss 宝藏池")]
    public List<WeightedItemDrop> BossTreasurePool { get; set; } = [];
}

public sealed class HeavenlyBossDef
{
    [Display(Name = "首领键")]
    [ReadOnly(true)]
    public string Key { get; set; } = "";
    [Display(Name = "首领名称")]
    public string Name { get; set; } = "";
    [Display(Name = "生命")]
    public long Hp { get; set; }
    [Display(Name = "攻击")]
    public long Atk { get; set; }
    [Display(Name = "防御")]
    public long Def { get; set; }
}

public sealed class WeightedItemDrop
{
    [Display(Name = "物品键")]
    public string Item { get; set; } = "";
    [Display(Name = "权重")]
    public int Weight { get; set; }
}
