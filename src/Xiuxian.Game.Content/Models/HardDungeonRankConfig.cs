namespace Xiuxian.Game.Content.Models;

public sealed class HardDungeonsConfigFile
{
    public int WeeklyLimit { get; set; } = 2;
    public int MinPartySize { get; set; } = 1;
    public int MaxPartySize { get; set; } = 3;
    public int RoundsPerFight { get; set; } = 3;
    public int BossDamagePerRound { get; set; } = 12;
    public int ManualResetLimit { get; set; } = 1;
    public int TokenCost { get; set; } = 5;
    public int EntryCooldownMinutes { get; set; } = 60;
    public List<HardDungeonDef> Dungeons { get; set; } = [];
}

public sealed class HardDungeonDef
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public long MinCombatPower { get; set; }
    public long BossPower { get; set; }
    public int MinLevel { get; set; }
    public string DropText { get; set; } = "";
    public int CodexStart { get; set; }
    public int CodexEnd { get; set; }
    public List<string> Skills { get; set; } = [];
    public double SkillPowerBonus { get; set; } = 1.0;
    public Dictionary<string, long> Rewards { get; set; } = new();
    public List<HardDungeonBossDef> Bosses { get; set; } = [];
}

public sealed class HardDungeonBossDef
{
    public string Name { get; set; } = "";
    public long Power { get; set; }
    public int Level { get; set; }
    public int CodexNo { get; set; }
    public List<string> Skills { get; set; } = [];
    public double SkillPowerBonus { get; set; } = 1.3;
}

public sealed class Rank3v3ConfigFile
{
    public long MinCombatPower { get; set; } = 5000;
    public int DailyMatches { get; set; } = 10;
    public int InitialScore { get; set; } = 1000;
    public int WinScore { get; set; } = 25;
    public int LoseScore { get; set; } = 10;
    public int ProtectedScore { get; set; } = 1200;
    public long WinCultivation { get; set; } = 3000;
    public long WinStones { get; set; } = 2000;
    public List<RankTier> Tiers { get; set; } = [];
}

public sealed class RankTier
{
    public string Name { get; set; } = "";
    public int MinScore { get; set; }
}
