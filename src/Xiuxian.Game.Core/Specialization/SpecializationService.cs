using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Specialization;
using Xiuxian.Game.Content;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Specialization;

public sealed class SpecializationService(XiuxianDbContext db, GameConfigStore config) : ISpecializationService
{
    public async Task<string> ShowSpecializationAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        if (p.Level < config.Specialization.MinLevel)
            return $"专精需 Lv.{config.Specialization.MinLevel} 开启";
        var current = string.IsNullOrEmpty(p.SpecializationKey)
            ? "未选择"
            : config.Specialization.Specs.FirstOrDefault(s => s.Key == p.SpecializationKey)?.Name ?? p.SpecializationKey;
        var lines = config.Specialization.Specs.Select(s => $"·{s.Name}（{s.Key}）{s.Desc}");
        return $"""
            =====🧙查看专精🧙=====
            当前：{current}
            {string.Join("\n", lines)}
            =================
            【选择专精#key】如选择专精#sword
            【技能】查看已学技能
            """;
    }

    public async Task<(bool Ok, string Reply)> ChooseSpecAsync(
        string wxId, string specKey, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.Level < config.Specialization.MinLevel)
            return (false, $"需要 Lv.{config.Specialization.MinLevel}");
        var spec = config.Specialization.Specs.FirstOrDefault(s =>
            s.Key.Equals(specKey, StringComparison.OrdinalIgnoreCase) || s.Name == specKey);
        if (spec is null) return (false, "专精不存在");
        if (!string.IsNullOrEmpty(p.SpecializationKey) && p.SpecializationKey != spec.Key)
            return (false, "已选专精，更换将清空技能熟练度（暂未开放更换）");
        if (p.SpecializationKey == spec.Key) return (false, "已是当前专精");
        p.SpecializationKey = spec.Key;
        p.SkillsJson = "{}";
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"⚔选定【{spec.Name}】！发送【技能】学习招式");
    }

    public async Task<string> ShowSkillsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        if (string.IsNullOrEmpty(p.SpecializationKey))
            return "请先【查看专精】并【选择专精#key】";
        var specName = config.Specialization.Specs.First(s => s.Key == p.SpecializationKey).Name;
        var levels = SkillStateHelper.LoadLevels(p);
        var lines = config.Specialization.Skills
            .Where(s => s.Spec == p.SpecializationKey)
            .Select(s =>
            {
                var lv = levels.GetValueOrDefault(s.Key);
                return $"·{s.Name} Lv.{lv}/{s.MaxLevel}";
            });
        var (hp, atk, def, hit, dodge, crit, res) = SkillStateHelper.SumBonuses(p, config);
        return $"""
            =====🧙技能·{specName}🧙=====
            加成 🩸{hp} 🗡{atk} 🛡{def} 命中{hit} 闪避{dodge}
            {string.Join("\n", lines)}
            =================
            【学习技能#key】
            """;
    }

    public async Task<(bool Ok, string Reply)> LearnSkillAsync(
        string wxId, string skillKey, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (string.IsNullOrEmpty(p.SpecializationKey)) return (false, "请先选择专精");
        var sk = config.Specialization.Skills.FirstOrDefault(s =>
            s.Key.Equals(skillKey, StringComparison.OrdinalIgnoreCase) || s.Name == skillKey);
        if (sk is null || sk.Spec != p.SpecializationKey) return (false, "技能不存在或不属于当前专精");
        var levels = SkillStateHelper.LoadLevels(p);
        var lv = levels.GetValueOrDefault(sk.Key);
        if (lv >= sk.MaxLevel) return (false, "技能已满级");
        var needInsight = sk.LearnInsight * (lv + 1);
        var needCult = sk.LearnCultivation * (lv + 1);
        if (p.Insight < needInsight) return (false, $"感悟不足 {p.Insight}/{needInsight}");
        if (p.Cultivation < needCult) return (false, $"修为不足 {p.Cultivation}/{needCult}");
        p.Insight -= needInsight;
        p.Cultivation -= needCult;
        levels[sk.Key] = lv + 1;
        SkillStateHelper.SaveLevels(p, levels);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"📘【{sk.Name}】升至 Lv.{lv + 1}");
    }
}
