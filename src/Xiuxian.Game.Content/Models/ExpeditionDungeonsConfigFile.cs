namespace Xiuxian.Game.Content.Models;

public sealed class ExpeditionDungeonsConfigFile
{
    public int WeeklyRunLimit { get; set; } = 4;
    public int TianJingCostPerExtraRun { get; set; } = 20;
    public int CrystalCostPerEntry { get; set; } = 300;
    public int EntryCooldownMinutes { get; set; } = 60;
    public int MaxRunsPerDungeonPerWeek { get; set; } = 7;
    public int MinPartySize { get; set; } = 1;
    public int MaxPartySize { get; set; } = 3;
    public string SpecialDropItem { get; set; } = "denglin_dianfeng";
    public double SpecialDropChance { get; set; } = 0.12;
    public List<ExpeditionDungeonDef> Dungeons { get; set; } = [];
    public List<ExpeditionDungeonDef> HardDungeons { get; set; } = [];
}

public sealed class ExpeditionDungeonDef
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public long MinCombatPower { get; set; }
    public string BossName { get; set; } = "";
    public long BossPowerMin { get; set; }
    public long BossPowerMax { get; set; }
    public int BossLevel { get; set; }
    public List<string> Skills { get; set; } = [];
    public double SkillPowerBonus { get; set; } = 1.25;
    public long RewardCultivation { get; set; }
    public long RewardStones { get; set; }
}
