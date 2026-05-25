namespace Xiuxian.Game.Content.Models;

public sealed class RealmsConfigFile
{
    public int Version { get; set; }
    public List<RealmEntry> Realms { get; set; } = [];
}

public sealed class RealmEntry
{
    public int MinLevel { get; set; }
    public int MaxLevel { get; set; }
    public string Name { get; set; } = "";
}

public sealed class MapsConfigFile
{
    public int Version { get; set; }
    public int PerPage { get; set; } = 7;
    public List<MapEntry> Maps { get; set; } = [];
}

public sealed class MapEntry
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Recommend { get; set; } = "";
    public int BossPower { get; set; }
    public int UnlockLevel { get; set; }
    public string? BossName { get; set; }
}

public sealed class ExpLevelsConfigFile
{
    public int Version { get; set; }
    public List<ExpAnchor> Anchors { get; set; } = [];
    public AfkBasePerHour AfkBasePerHour { get; set; } = new();
    public int MaxAfkHours { get; set; } = 12;
    public int MaxAfkHoursWithDelayToken { get; set; } = 24;
    public int DelaySpiritCrystalPerHour { get; set; } = 30;
}

public sealed class ExpAnchor
{
    public int Level { get; set; }
    public long ExpToNext { get; set; }
}

public sealed class AfkBasePerHour
{
    public long Cultivation { get; set; }
    public long SpiritStones { get; set; }
    public long Insight { get; set; }
}
