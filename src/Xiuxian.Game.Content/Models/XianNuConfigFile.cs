namespace Xiuxian.Game.Content.Models;

public sealed class XianNuConfigFile
{
    public int Version { get; set; } = 1;
    public long BaseContractPrice { get; set; } = 200;
    public double RansomMultiplier { get; set; } = 1.1;
    public long MinBetCrystals { get; set; } = 200;
    public long MaxBetCrystals { get; set; } = 5000;
    public double WinnerHouseCutPercent { get; set; } = 10;
    public int CharmPerContractPrice { get; set; } = 5;
    public int Daily3v3Limit { get; set; } = 5;
}
