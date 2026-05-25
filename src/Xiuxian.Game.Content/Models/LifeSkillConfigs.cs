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
    public List<DropEntry> Drops { get; set; } = [];
}

public sealed class DropEntry
{
    public string Item { get; set; } = "";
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
