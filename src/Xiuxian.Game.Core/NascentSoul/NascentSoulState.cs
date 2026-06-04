namespace Xiuxian.Game.Core.NascentSoul;

public sealed class NascentSoulState
{
    public int SchemaVersion { get; set; } = 2;
    public int Level { get; set; } = 1;
    /// <summary>已完成凝练的最高重数 0-7。</summary>
    public int RealmTier { get; set; }
    public long YuanLi { get; set; }
    public int SpiritMarrow { get; set; }
    public int ExploresToday { get; set; }
    public int BonusSpiritCap { get; set; }
    public int BonusSpiritRegenPer6s { get; set; }
    public List<NascentTierRoll> Tiers { get; set; } = [];
    public Dictionary<string, int> MapProgress { get; set; } = new(StringComparer.Ordinal);
    public Dictionary<string, int> MapSpecialEvents { get; set; } = new(StringComparer.Ordinal);
    public Dictionary<string, int> ExplorePityCounter { get; set; } = new(StringComparer.Ordinal);
    public NascentExplorePending? PendingExplore { get; set; }
    public NascentRelicPendingReward? RelicPending { get; set; }
    public long? RegisteredRelicRoomId { get; set; }
    public long DisturbCooldownUntilUnix { get; set; }
}

public sealed class NascentTierRoll
{
    public int Tier { get; set; }
    public string AptitudeElement { get; set; } = "";
    public int Aptitude { get; set; }
    public double DivineSense { get; set; }
    public double Life { get; set; }
    public double Attack { get; set; }
    public double Defense { get; set; }
    public List<NascentSpecialBonus> Specials { get; set; } = [];
}

public sealed class NascentSpecialBonus
{
    public string Kind { get; set; } = "";
    public double Percent { get; set; }
}

public sealed class NascentExplorePending
{
    public int MapId { get; set; }
    public string MapName { get; set; } = "";
    public string Title { get; set; } = "";
    public string Narrative { get; set; } = "";
    public List<NascentExploreChoice> Choices { get; set; } = [];
    public int YuanLiReward { get; set; }
}

public sealed class NascentExploreChoice
{
    public string Label { get; set; } = "";
    public string OutcomeKey { get; set; } = "";
}

public sealed class NascentRelicPendingReward
{
    public int MapLevel { get; set; }
    public int Rank { get; set; }
    public bool Claimed { get; set; }
}

public sealed class NascentComputedStats
{
    public int DivineSense { get; init; }
    public int Life { get; init; }
    public int Attack { get; init; }
    public int Defense { get; init; }
    public Dictionary<string, int> AptitudeByElement { get; init; } = new(StringComparer.Ordinal);
    public double LifePct { get; init; }
    public double AttackPct { get; init; }
    public double DefensePct { get; init; }
    public double SensePct { get; init; }
}
