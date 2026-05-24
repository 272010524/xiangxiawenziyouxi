namespace Xiuxian.Game.Content.Models;

public sealed class HeartMethodsConfigFile
{
    public int ConvertCrystalCost { get; set; } = 10;
    public long ConvertMin { get; set; } = 10000;
    public long ConvertMax { get; set; } = 1000000;
    public string ScrollItem { get; set; } = "xinfa_canjuan";
    public string BreakthroughItem { get; set; } = "xinfa_zhenjie";
    public int BreakthroughCapGain { get; set; } = 10;
    public int AbsoluteMaxLevel { get; set; } = 100;
    public int ExchangeScrollCost { get; set; } = 10;
    public int ExchangeScrollYield { get; set; } = 1;
    public List<HeartMethodDef> Methods { get; set; } = [];
}

public sealed class HeartMethodDef
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public int MaxLevel { get; set; } = 50;
    public int HpPerLevel { get; set; }
    public int AtkPerLevel { get; set; }
    public int DefPerLevel { get; set; }
    public double AfkCultBonusPerLevel { get; set; }
    public long BaseInsightCost { get; set; }
    public int ScrollsPerLevel { get; set; }
}
