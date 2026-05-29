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
    /// <summary>菜单/组队展示用短名，如「诸神黄昏」。</summary>
    public string ShortName { get; set; } = "";
    public long MinCombatPower { get; set; }
    public string BossName { get; set; } = "";
    public long BossPowerMin { get; set; }
    public long BossPowerMax { get; set; }
    public int BossLevel { get; set; }
    public string Physique { get; set; } = "";
    public string Domain { get; set; } = "";
    public string SpecialSoulSkill { get; set; } = "";
    public string EnterSceneLine1 { get; set; } = "";
    public string EnterSceneLine2 { get; set; } = "";
    public List<string> Skills { get; set; } = [];
    public double SkillPowerBonus { get; set; } = 1.25;
    public long RewardCultivation { get; set; }
    public long RewardStones { get; set; }
    public List<ExpeditionBossSkillPlan> BossSkillRotation { get; set; } = [];

    public string DisplayShortName =>
        string.IsNullOrWhiteSpace(ShortName) ? Name : ShortName;
}
