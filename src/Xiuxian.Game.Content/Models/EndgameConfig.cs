namespace Xiuxian.Game.Content.Models;

public sealed class EndgameConfigFile
{
    public int MaxLevel { get; set; } = 360;
    public List<EndgameStageDef> Stages { get; set; } = [];
}

public sealed class EndgameStageDef
{
    public string Key { get; set; } = "";
    public string Title { get; set; } = "";
    public int GateLevel { get; set; }
    public int TargetLevel { get; set; }
    public long CultivationCost { get; set; }
    public long XianqiInsightCost { get; set; }
    public string? RealmName { get; set; }
    public string? RealmPrefix { get; set; }
    public string? RealmSuffix { get; set; }
    public List<EndgameItemCost> Items { get; set; } = [];
    public List<EndgamePathDef> Paths { get; set; } = [];
    public string? ShengeItem { get; set; }
    public int ShengeCount { get; set; }
    public int FragmentCount { get; set; }
}

public sealed class EndgameItemCost
{
    public string Key { get; set; } = "";
    public int Count { get; set; }
}

public sealed class EndgamePathDef
{
    public string Key { get; set; } = "";
    public string Label { get; set; } = "";
    public List<string> Aliases { get; set; } = [];
    public string FragmentItem { get; set; } = "";
    public int FragmentCount { get; set; }
    public string RealmPrefix { get; set; } = "";
}
