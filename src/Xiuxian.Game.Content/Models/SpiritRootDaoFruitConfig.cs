namespace Xiuxian.Game.Content.Models;

public sealed class SpiritRootsConfigFile
{
    public int WuxingMinLevel { get; set; } = 31;
    public int VariantMinLevel { get; set; } = 91;
    public List<ElementDef> Elements { get; set; } = [];
    public List<WuxingSkillDef> WuxingSkills { get; set; } = [];
    public List<VariantRootDef> Variants { get; set; } = [];
    public int VariantBaseLevel { get; set; } = 5;
    public long VariantLearnCultivation { get; set; } = 80000;
    public long VariantLearnInsight { get; set; } = 5000;
}

public sealed class ElementDef
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string Counter { get; set; } = "";
    public string CounteredBy { get; set; } = "";
}

public sealed class WuxingSkillDef
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string Element { get; set; } = "";
    public int MaxLevel { get; set; } = 10;
    public int AtkPerLevel { get; set; }
    public int DefPerLevel { get; set; }
    public int HpPerLevel { get; set; }
    public int HitPerLevel { get; set; }
    public long LearnCultivation { get; set; }
    public long LearnInsight { get; set; }
}

public sealed class VariantRootDef
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string Counter { get; set; } = "";
    public string SkillKey { get; set; } = "";
    public string SkillName { get; set; } = "";
    public int AtkPerLevel { get; set; }
}

public sealed class DaoFruitsConfigFile
{
    public string FruitItem { get; set; } = "dao_guo";
    public int DailyOpenLimit { get; set; } = 10;
    public List<DaoFruitDropDef> Drops { get; set; } = [];
}

public sealed class DaoFruitDropDef
{
    public int Weight { get; set; }
    public string Type { get; set; } = "";
    public long Min { get; set; }
    public long Max { get; set; }
    public string? ItemKey { get; set; }
    public int Count { get; set; } = 1;
}
