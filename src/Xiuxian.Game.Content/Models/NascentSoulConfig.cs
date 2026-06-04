using System.ComponentModel.DataAnnotations;

namespace Xiuxian.Game.Content.Models;

public sealed class NascentSoulConfigFile
{
    public int Version { get; set; } = 2;
    public string Status { get; set; } = "active";
    public int MinPlayerLevel { get; set; } = 91;
    public int DailyExploreLimit { get; set; } = 20;
    public int MaxNascentLevel { get; set; } = 200;
    public int IdentifyDivineSenseMin { get; set; } = 1000;
    public NascentSoulItemsConfig Items { get; set; } = new();
    public List<NascentRealmTier> RealmTiers { get; set; } = [];
    public List<string> AptitudeElements { get; set; } = [];
    public List<string> SpecialStatKinds { get; set; } = [];
    public double SpecialPercentMin { get; set; } = 1.1;
    public double SpecialPercentMax { get; set; } = 6.0;
    public double SpecialPercentDecimalMin { get; set; } = 0.1;
    public double SpecialPercentDecimalMax { get; set; } = 0.9;
    public int DinglingCostOneLock { get; set; } = 1;
    public int DinglingCostTwoLock { get; set; } = 3;
    public NascentYuanLiCurve LevelUpYuanLi { get; set; } = new();
    public NascentSpiritMarrowCostConfig SpiritMarrowCost { get; set; } = new();
    public NascentDisturbConfig Disturb { get; set; } = new();
    public NascentRelicConfig Relic { get; set; } = new();
}

public sealed class NascentSoulItemsConfig
{
    public string HuayingPill { get; set; } = "huayingdan";
    public string InnateFluid { get; set; } = "xiantian_lingye";
    public string DinglingCharm { get; set; } = "yuanying_dingling";
    public string SpiritMarrow { get; set; } = "lingsui";
}

public sealed class NascentRealmTier
{
    public int Tier { get; set; }
    public string Name { get; set; } = "";
    public int Pills { get; set; }
    public int InnateFluid { get; set; }
    public int CapAptitude { get; set; }
    public double CapDivineSense { get; set; }
    public double CapLife { get; set; }
    public double CapAttack { get; set; }
    public double CapDefense { get; set; }
    public int SpecialCount { get; set; }
}

public sealed class NascentYuanLiCurve
{
    public long BaseLevel1 { get; set; } = 100;
    public long Level100 { get; set; } = 500_000;
    public long Level101 { get; set; } = 1_000_000;
}

public sealed class NascentSpiritMarrowCostConfig
{
    public int Tier1Base { get; set; } = 10;
    public List<NascentLevelBracket> Brackets { get; set; } = [];
}

public sealed class NascentLevelBracket
{
    public int FromLevel { get; set; }
    public int ToLevel { get; set; }
    public int IncrementPerLevel { get; set; }
}

public sealed class NascentDisturbConfig
{
    public int CooldownSeconds { get; set; } = 180;
    public int StealSpiritStonesChancePermille { get; set; } = 100;
    public int StealMin { get; set; } = 100;
    public int StealMax { get; set; } = 3000;
    public int FailChancePermille { get; set; } = 500;
}

public sealed class NascentRelicConfig
{
    public int MaxPlayers { get; set; } = 8;
    public int OpenWaitMinutes { get; set; } = 15;
    public int SpawnChancePermille { get; set; } = 50;
    public int SpawnChanceLast3MapsPermille { get; set; } = 33;
    public int PityExplores { get; set; } = 60;
}

public sealed class NascentExploreConfigFile
{
    public int Version { get; set; } = 1;
    public string Status { get; set; } = "active";
    public List<NascentExploreMapDef> Maps { get; set; } = [];
    public int[] ProgressPerExplore { get; set; } = [6, 12];
    public int SpiritMarrowEventChancePermille { get; set; } = 67;
    public List<NascentSpiritMarrowMapTier> SpiritMarrowByMapTier { get; set; } = [];
    public int YuanLiBaseByMap { get; set; } = 800;
    public int YuanLiPerMap { get; set; } = 120;
    public List<NascentSpecialEventPity> SpecialEventPity { get; set; } = [];
    public List<NascentSpecialMilestone> SpecialMilestones { get; set; } = [];
}

public sealed class NascentExploreMapDef
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int RequiredDivineSense { get; set; }
}

public sealed class NascentSpiritMarrowMapTier
{
    public int MapFrom { get; set; }
    public int MapTo { get; set; }
    public int Min { get; set; }
    public int Max { get; set; }
}

public sealed class NascentSpecialEventPity
{
    public int MapFrom { get; set; }
    public int MapTo { get; set; }
    public int ChancePermille { get; set; }
    public int Pity { get; set; }
}

public sealed class NascentSpecialMilestone
{
    public int MapFrom { get; set; }
    public int MapTo { get; set; }
    public int EventsRequired { get; set; }
}

public sealed class XianYuanConfigFile
{
    public int Version { get; set; } = 2;
    public string UnidentifiedItem { get; set; } = "weijianding_xianyuan";
    public int IdentifyDivineSenseMin { get; set; } = 1000;
    public List<XianYuanEntry> Entries { get; set; } = [];
    public List<XianYuanCollectionTier> CollectionTiers { get; set; } = [];
    public int SenseLocationChancePermille { get; set; } = 100;
}

public sealed class XianYuanEntry
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public string Stat { get; set; } = "";
}

public sealed class XianYuanCollectionTier
{
    public int MaxTotalLevel { get; set; }
    public int PerCount { get; set; }
    public int LifeFlat { get; set; }
    public int AttackFlat { get; set; }
    public int DefenseFlat { get; set; }
    public int SenseFlat { get; set; }
}
