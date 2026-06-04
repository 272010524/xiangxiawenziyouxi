namespace Xiuxian.Game.Content.Models;

public sealed class TimeSpacePowersConfigFile
{
    public int SchemaVersion { get; set; } = 1;
    public string Status { get; set; } = "draft";
    public TimeSpaceFruitsDef Fruits { get; set; } = new();
    public List<TimeSpacePassiveDef> Passives { get; set; } = [];
}

public sealed class TimeSpaceFruitsDef
{
    public TimeSpaceFruitDef TimeFruit { get; set; } = new();
    public TimeSpaceFruitDef SpaceFruit { get; set; } = new();
}

public sealed class TimeSpaceFruitDef
{
    public int ConsumeCountForPower { get; set; } = 100;
    public string Grants { get; set; } = "";
    public string PassiveKey { get; set; } = "";
}

public sealed class TimeSpacePassiveDef
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string Trigger { get; set; } = "";
    public double HpBelowPercent { get; set; } = 50;
    public int MaxPerDuel { get; set; } = 1;
    public int Priority { get; set; }
    public bool RestoreLastRound { get; set; }
    public bool DodgeNextAttack { get; set; }
}
