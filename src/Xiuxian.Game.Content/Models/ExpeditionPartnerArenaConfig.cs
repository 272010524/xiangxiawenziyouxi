namespace Xiuxian.Game.Content.Models;

public sealed class ExpeditionConfigFile
{
    public int WeeklyRunsPerCampaign { get; set; } = 2;
    public int BossesPerRun { get; set; } = 5;
    public int RestHealPercent { get; set; } = 20;
    public string TokenItem { get; set; } = "zhengfaling";
    public int TokenExtraWeeklyRun { get; set; } = 1;
    public int TokenRewardBonusPercent { get; set; } = 15;
    public List<ExpeditionCampaign> Campaigns { get; set; } = [];
}

public sealed class ExpeditionCampaign
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public long MinCombatPower { get; set; }
    public long RewardCultivation { get; set; }
    public long RewardStones { get; set; }
    public List<ExpeditionBoss> Bosses { get; set; } = [];
}

public sealed class ExpeditionBoss
{
    public string Name { get; set; } = "";
    public long Power { get; set; }
    public string Domain { get; set; } = "";
    public List<string> Skills { get; set; } = [];
    public double SkillPowerBonus { get; set; } = 1.0;
}

public sealed class ArenaConfigFile
{
    public long EntryCostStones { get; set; } = 1000;
    public long WinCultivation { get; set; } = 2000;
    public int WinStonesLootPercent { get; set; } = 1;
    public int LoseStoneLossPercent { get; set; } = 1;
    public int DropEquipChancePercent { get; set; } = 5;
    public bool NoRedNamePenalty { get; set; } = true;
}

public sealed class PartnerConfigFile
{
    public int DualCultivateBondExp { get; set; } = 10;
    public long DualCultivateCultivation { get; set; } = 5000;
    public int BondExpPerLevel { get; set; } = 100;
    public int MaxBondLevel { get; set; } = 50;
    public PartnerStatBonus StatBonusPerLevel { get; set; } = new();
}

public sealed class PartnerStatBonus
{
    public int Hp { get; set; }
    public int Atk { get; set; }
    public int Def { get; set; }
}
