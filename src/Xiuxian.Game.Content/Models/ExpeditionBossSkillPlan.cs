namespace Xiuxian.Game.Content.Models;

public static class ExpeditionBossSkillTypes
{
    public const string NormalAttack = "normal";
    public const string SingleDebuff = "single_debuff";
    public const string MultiAttack = "multi_attack";
    public const string MultiAttackExtraHp = "multi_attack_extra_hp";
}

public static class ExpeditionBossDebuffs
{
    public const string Petrify = "petrify";
}

public sealed class ExpeditionBossSkillPlan
{
    public string Name { get; set; } = "";
    public string Type { get; set; } = ExpeditionBossSkillTypes.NormalAttack;
    public string Debuff { get; set; } = "";
    public double PowerScale { get; set; } = 1.0;
    public int ExtraMaxHpLossPercent { get; set; }
}
