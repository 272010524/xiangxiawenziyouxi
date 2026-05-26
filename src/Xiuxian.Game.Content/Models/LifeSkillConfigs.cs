using System.ComponentModel.DataAnnotations;

namespace Xiuxian.Game.Content.Models;

public sealed class LifeSkillsConfigFile
{
    [Display(Name = "基础体力")]
    public int EnergyBase { get; set; } = 100;
    public int EnergyPerLevelAfter180 { get; set; } = 1;
    public int EnergyCap { get; set; } = 200;
    public int EnergyCostMinePerAction { get; set; } = 5;
    public int EnergyCostHerbPerAction { get; set; } = 5;
    public int EnergyCostForge { get; set; } = 10;
    public int EnergyCostAlchemy { get; set; } = 10;
    public int MaxAfkHours { get; set; } = 12;
    public int MineExpPerHour { get; set; } = 10;
    public int HerbExpPerHour { get; set; } = 10;
    public int ForgeExpPerCraft { get; set; } = 8;
    public int AlchemyExpPerCraft { get; set; } = 8;
}

public sealed class GatheringAreasFile
{
    public List<GatheringArea> Areas { get; set; } = [];
}

public sealed class GatheringArea
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int MinLevel { get; set; }
    public int MinMineLevel { get; set; }
    public int MinHerbLevel { get; set; }
    /// <summary>采药区域列表「出现:」说明。</summary>
    public string AppearHint { get; set; } = "";
    /// <summary>地图详情收益行，如「灵草收益」「仙草收益」。</summary>
    public string YieldLabel { get; set; } = "仙草收益";
    public int YieldPerHour { get; set; } = 20;
    /// <summary>详情页是否在丹药分组前打印 -----------------</summary>
    public bool UseGroupSeparators { get; set; }
    public List<DropEntry> Drops { get; set; } = [];
}

public sealed class DropEntry
{
    public string Item { get; set; } = "";
    /// <summary>详情页展示名称（当 items.json 中缺少对应 key 时依然可展示）。</summary>
    public string? DisplayName { get; set; }
    /// <summary>详情展示分组标题，如「初品聚灵修为丹:」</summary>
    public string? Group { get; set; }
    public int Min { get; set; }
    public int Max { get; set; }
    public bool PerHour { get; set; }
}

public sealed class ItemsConfigFile
{
    public List<ItemDef> Items { get; set; } = [];
}

public sealed class ItemDef
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public int Attack { get; set; }
    public int Defense { get; set; }
    public int Hp { get; set; }
    public int Hit { get; set; }
}

public sealed class AlchemyRecipesFile
{
    [Display(Name = "配方列表")]
    public List<AlchemyRecipe> Recipes { get; set; } = [];
}

public sealed class AlchemyRecipe
{
    [Display(Name = "配方编号")]
    [System.ComponentModel.ReadOnly(true)]
    public int Id { get; set; }
    [Display(Name = "配方名称")]
    public string Name { get; set; } = "";
    [Display(Name = "产出物品键")]
    public string Output { get; set; } = "";
    [Display(Name = "产出数量")]
    public int Count { get; set; } = 1;
    [Display(Name = "最低炼丹等级")]
    public int MinAlchemyLevel { get; set; }
    [Display(Name = "材料消耗(键=数量,逗号分隔)")]
    public Dictionary<string, int> Cost { get; set; } = new();
    [Display(Name = "每日次数上限")]
    public int DailyLimit { get; set; } = 99;
}

public sealed class ForgeRecipesFile
{
    public List<ForgeRecipe> Recipes { get; set; } = [];
}

public sealed class ForgeRecipe
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Slot { get; set; } = "";
    public string Realm { get; set; } = "";
    public int MinForgeLevel { get; set; }
    public Dictionary<string, int> Cost { get; set; } = new();
    public int BonusAttack { get; set; }
    public int BonusDefense { get; set; }
    public double SuccessRate { get; set; } = 0.8;
}
