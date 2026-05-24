namespace Xiuxian.Game.Content.Models;

public sealed class ParadiseConfigFile
{
    public int DailyBetLimit { get; set; } = 50;
    public long MinBetSpiritStones { get; set; } = 100;
    public long MaxBetSpiritStones { get; set; } = 100_000;
    public double WinMultiplier { get; set; } = 1.9;
    public List<ParadiseGameDef> Games { get; set; } = [];
}

public sealed class ParadiseGameDef
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public List<ParadiseChoiceDef> Choices { get; set; } = [];
}

public sealed class ParadiseChoiceDef
{
    public string Key { get; set; } = "";
    public string Label { get; set; } = "";
    public List<string> Aliases { get; set; } = [];
}
