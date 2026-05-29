using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.ExpeditionDungeons;

/// <summary>征伐副本内置默认（无需手改 JSON 即可开战）。</summary>
internal static class ExpeditionDungeonDefaults
{
    internal static ExpeditionDungeonDef Clone(ExpeditionDungeonDef d) => new()
    {
        Id = d.Id,
        Name = d.Name,
        ShortName = d.ShortName,
        MinCombatPower = d.MinCombatPower,
        BossName = d.BossName,
        BossPowerMin = d.BossPowerMin,
        BossPowerMax = d.BossPowerMax,
        BossLevel = d.BossLevel,
        Physique = d.Physique,
        Domain = d.Domain,
        SpecialSoulSkill = d.SpecialSoulSkill,
        EnterSceneLine1 = d.EnterSceneLine1,
        EnterSceneLine2 = d.EnterSceneLine2,
        Skills = d.Skills.ToList(),
        SkillPowerBonus = d.SkillPowerBonus,
        RewardCultivation = d.RewardCultivation,
        RewardStones = d.RewardStones,
        BossSkillRotation = d.BossSkillRotation.ToList()
    };

    internal static ExpeditionDungeonDef Enrich(ExpeditionDungeonDef d, bool hard)
    {
        var t = GetTemplate(d.Id, hard);
        d.ShortName = string.IsNullOrWhiteSpace(d.ShortName) ? t.ShortName : d.ShortName;
        d.Physique = string.IsNullOrWhiteSpace(d.Physique) ? t.Physique : d.Physique;
        d.Domain = string.IsNullOrWhiteSpace(d.Domain) ? t.Domain : d.Domain;
        d.SpecialSoulSkill = string.IsNullOrWhiteSpace(d.SpecialSoulSkill) ? t.SpecialSoulSkill : d.SpecialSoulSkill;
        d.EnterSceneLine1 = string.IsNullOrWhiteSpace(d.EnterSceneLine1) ? t.EnterSceneLine1 : d.EnterSceneLine1;
        d.EnterSceneLine2 = string.IsNullOrWhiteSpace(d.EnterSceneLine2) ? t.EnterSceneLine2 : d.EnterSceneLine2;
        if (d.BossSkillRotation.Count == 0)
            d.BossSkillRotation = t.BossSkillRotation.ToList();
        return d;
    }

    internal static List<ExpeditionBossSkillPlan> GetBossRotation(int dungeonId, bool hard) =>
        GetTemplate(dungeonId, hard).BossSkillRotation.ToList();

    private static ExpeditionDungeonDef GetTemplate(int id, bool hard) => (id, hard) switch
    {
        (2, false) => MedusaNormal,
        (2, true) => MedusaHard,
        (1, true) => EastHard,
        _ => EastNormal
    };

    private static readonly ExpeditionDungeonDef EastNormal = new()
    {
        Id = 1,
        ShortName = "东征",
        Physique = "混沌神体",
        Domain = "神魔战场",
        SpecialSoulSkill = "神魔灭世波",
        EnterSceneLine1 = "🚶🏻‍♂宇来到了东征前线，蛮夷神魔盘踞关隘",
        EnterSceneLine2 = "🗺远方亚非神魔缓缓现身，战意冲霄，战斗吧！",
        BossSkillRotation =
        [
            new() { Name = "普通攻击", Type = ExpeditionBossSkillTypes.NormalAttack, PowerScale = 1.0 },
            new() { Name = "普通攻击", Type = ExpeditionBossSkillTypes.NormalAttack, PowerScale = 1.0 },
            new() { Name = "神魔灭世波", Type = ExpeditionBossSkillTypes.MultiAttack, PowerScale = 1.3 }
        ]
    };

    private static readonly ExpeditionDungeonDef MedusaNormal = new()
    {
        Id = 2,
        ShortName = "诸神黄昏",
        BossName = "美杜莎",
        Physique = "魅神体",
        Domain = "红姬欢狱",
        SpecialSoulSkill = "美杜莎凝视",
        EnterSceneLine1 = "🚶🏻‍♂宇来到了诸神决战之地，登临巅峰，称霸诸天，在此一举",
        EnterSceneLine2 = "🗺夕阳缓缓落下，角落处一方神明淡漠朝你走来，战斗吧！",
        BossSkillRotation =
        [
            new() { Name = "普通攻击", Type = ExpeditionBossSkillTypes.NormalAttack, PowerScale = 1.0 },
            new() { Name = "普通攻击", Type = ExpeditionBossSkillTypes.NormalAttack, PowerScale = 1.0 },
            new() { Name = "美杜莎凝视", Type = ExpeditionBossSkillTypes.SingleDebuff, Debuff = ExpeditionBossDebuffs.Petrify, PowerScale = 1.35 },
            new() { Name = "魅惑之吻", Type = ExpeditionBossSkillTypes.MultiAttack, PowerScale = 1.2 },
            new() { Name = "魅惑之吻", Type = ExpeditionBossSkillTypes.MultiAttack, PowerScale = 1.2 },
            new() { Name = "心相乐舞", Type = ExpeditionBossSkillTypes.MultiAttackExtraHp, PowerScale = 1.4, ExtraMaxHpLossPercent = 30 },
            new() { Name = "普通攻击", Type = ExpeditionBossSkillTypes.NormalAttack, PowerScale = 1.0 }
        ]
    };

    private static readonly ExpeditionDungeonDef EastHard = new()
    {
        Id = 1,
        ShortName = "困难东征",
        Physique = "灭世魔体",
        Domain = "混沌神魔域",
        SpecialSoulSkill = "灭世神魔击",
        BossSkillRotation =
        [
            new() { Name = "普通攻击", Type = ExpeditionBossSkillTypes.NormalAttack, PowerScale = 1.0 },
            new() { Name = "灭世神魔击", Type = ExpeditionBossSkillTypes.MultiAttack, PowerScale = 1.5 }
        ]
    };

    private static readonly ExpeditionDungeonDef MedusaHard = new()
    {
        Id = 2,
        ShortName = "困难诸神黄昏",
        BossName = "诸天神魔·终焉",
        Physique = "终焉神体",
        Domain = "诸神黄昏",
        SpecialSoulSkill = "终焉审判",
        BossSkillRotation =
        [
            new() { Name = "普通攻击", Type = ExpeditionBossSkillTypes.NormalAttack, PowerScale = 1.0 },
            new() { Name = "终焉审判", Type = ExpeditionBossSkillTypes.SingleDebuff, Debuff = ExpeditionBossDebuffs.Petrify, PowerScale = 1.5 },
            new() { Name = "魅惑之吻", Type = ExpeditionBossSkillTypes.MultiAttack, PowerScale = 1.35 },
            new() { Name = "心相乐舞", Type = ExpeditionBossSkillTypes.MultiAttackExtraHp, PowerScale = 1.5, ExtraMaxHpLossPercent = 35 }
        ]
    };
}
