namespace Xiuxian.Game.Content.Models;

public sealed class ConstitutionConfigFile
{
    public int MinLevel { get; set; } = 91;
    public long AwakenBoundTianJing { get; set; } = 500;
    public long SwitchBoundTianJing { get; set; } = 3000;
    public string DefaultKey { get; set; } = "innate";
    public List<ConstitutionDef> Constitutions { get; set; } = [];
}

public sealed class ConstitutionDef
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string Desc { get; set; } = "";
    public string DomainName { get; set; } = "";
    public int DomainLevel1BonusPercent { get; set; } = 5;
    public int DomainLevel2BonusPercent { get; set; } = 10;
    public List<DivineSkillDef> DivineSkills { get; set; } = [];
}

public sealed class DivineSkillDef
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public int MinDomainLevel { get; set; } = 1;
    public int PowerBonusPercent { get; set; }
    public long LearnCultivation { get; set; }
    public long LearnInsight { get; set; }
}
