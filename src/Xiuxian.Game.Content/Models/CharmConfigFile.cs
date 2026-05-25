namespace Xiuxian.Game.Content.Models;

public sealed class CharmConfigFile
{
    public int Version { get; set; } = 1;
    public int FlowersPerGift { get; set; } = 1;
    public int CharmPerFlower { get; set; } = 1;
    public int PartnerExtraCharm { get; set; } = 1;
    public int MaxFlowersPerDay { get; set; } = 99;
    public List<CharmRankBonusDef> WeeklyTopBonuses { get; set; } =
    [
        new() { Rank = 1, CultivationBonusPercent = 20 },
        new() { Rank = 2, CultivationBonusPercent = 16 },
        new() { Rank = 3, CultivationBonusPercent = 12 },
        new() { Rank = 4, CultivationBonusPercent = 9 },
        new() { Rank = 5, CultivationBonusPercent = 6 },
    ];
}

public sealed class CharmRankBonusDef
{
    public int Rank { get; set; }
    public int CultivationBonusPercent { get; set; }
}
