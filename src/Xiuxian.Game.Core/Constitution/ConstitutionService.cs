using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Constitution;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Constitution;

public sealed class ConstitutionService(XiuxianDbContext db, GameConfigStore config) : IConstitutionService
{
    public async Task<string> ShowConstitutionAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var state = ConstitutionStateHelper.Load(p);
        var def = ConstitutionStateHelper.GetActiveDef(p, config);
        if (def is null) return "体质数据异常";
        var owned = state.OwnedKeys.Select(k =>
            config.Constitution.Constitutions.FirstOrDefault(c => c.Key == k)?.Name ?? k);
        var skills = def.DivineSkills.Select(s =>
        {
            var learned = state.LearnedDivineSkills.Contains(s.Key) ? "✅" : "○";
            return $"{learned}{s.Name}（领域Lv.{s.MinDomainLevel}）";
        });
        var domainStatus = state.DomainEnabled ? "开启" : "关闭";
        var mul = (int)((ConstitutionStateHelper.GetCombatPowerMultiplier(p, config) - 1) * 100);
        return $"""
            =====🧙体质🧙=====
            当前：【{def.Name}】{def.Desc}
            领域：{def.DomainName} Lv.{state.DomainLevel}（{domainStatus}）战斗+{mul}%
            已拥有：{string.Join("、", owned)}
            神技：
            {string.Join("\n", skills)}
            =================
            【觉醒体质#key】【切换体质#key】
            【领域开】【领域关】【升级领域】
            【领悟神技#key】（Lv.{config.Constitution.MinLevel}+）
            key: huanggu/wuxing/yuanling/foxian/zhouling
            """;
    }

    public async Task<(bool Ok, string Reply)> AwakenConstitutionAsync(
        string wxId, string constitutionKey, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.Level < config.Constitution.MinLevel)
            return (false, $"需要 Lv.{config.Constitution.MinLevel}");
        var def = FindConstitution(constitutionKey);
        if (def is null) return (false, "体质不存在");
        if (def.Key == config.Constitution.DefaultKey)
            return (false, "先天灵体无需觉醒");
        var state = ConstitutionStateHelper.Load(p);
        if (state.OwnedKeys.Contains(def.Key))
            return (false, "已拥有该体质，请【切换体质】");
        if (p.BoundTianJing < config.Constitution.AwakenBoundTianJing)
            return (false, $"需要绑定天晶×{config.Constitution.AwakenBoundTianJing}");
        p.BoundTianJing -= config.Constitution.AwakenBoundTianJing;
        state.OwnedKeys.Add(def.Key);
        p.ConstitutionKey = def.Key;
        ConstitutionStateHelper.Save(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"✨觉醒【{def.Name}】！领域【{def.DomainName}】已激活");
    }

    public async Task<(bool Ok, string Reply)> SwitchConstitutionAsync(
        string wxId, string constitutionKey, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var def = FindConstitution(constitutionKey);
        if (def is null) return (false, "体质不存在");
        var state = ConstitutionStateHelper.Load(p);
        if (!state.OwnedKeys.Contains(def.Key))
        {
            if (p.BoundTianJing < config.Constitution.SwitchBoundTianJing)
                return (false, $"未拥有，觉醒需{config.Constitution.AwakenBoundTianJing}或切换未拥有需{config.Constitution.SwitchBoundTianJing}天晶");
            p.BoundTianJing -= config.Constitution.SwitchBoundTianJing;
            state.OwnedKeys.Add(def.Key);
        }
        p.ConstitutionKey = def.Key;
        state.LearnedDivineSkills.RemoveAll(k =>
            !def.DivineSkills.Any(s => s.Key == k));
        ConstitutionStateHelper.Save(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🔄切换为【{def.Name}】");
    }

    public async Task<(bool Ok, string Reply)> SetDomainAsync(
        string wxId, bool enabled, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var state = ConstitutionStateHelper.Load(p);
        state.DomainEnabled = enabled;
        ConstitutionStateHelper.Save(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, enabled ? "🌀领域已开启（比武场等战斗生效）" : "🌀领域已关闭");
    }

    public async Task<(bool Ok, string Reply)> UpgradeDomainAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.Level < config.Constitution.MinLevel) return (false, $"需要 Lv.{config.Constitution.MinLevel}");
        var state = ConstitutionStateHelper.Load(p);
        if (state.DomainLevel >= 2) return (false, "领域已达2级");
        var costCult = 300_000L;
        var costInsight = 20_000L;
        if (p.Cultivation < costCult) return (false, $"需要修为×{costCult}");
        if (p.Insight < costInsight) return (false, $"需要感悟×{costInsight}");
        p.Cultivation -= costCult;
        p.Insight -= costInsight;
        state.DomainLevel = 2;
        ConstitutionStateHelper.Save(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, "🌀领域升至2级！可领悟2级神技");
    }

    public async Task<(bool Ok, string Reply)> LearnDivineSkillAsync(
        string wxId, string skillKey, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var def = ConstitutionStateHelper.GetActiveDef(p, config);
        if (def is null) return (false, "体质数据异常");
        var sk = def.DivineSkills.FirstOrDefault(s =>
            s.Key.Equals(skillKey, StringComparison.OrdinalIgnoreCase) || s.Name == skillKey);
        if (sk is null) return (false, "神技不存在或不属于当前体质");
        var state = ConstitutionStateHelper.Load(p);
        if (state.DomainLevel < sk.MinDomainLevel)
            return (false, $"需要领域 Lv.{sk.MinDomainLevel}");
        if (state.LearnedDivineSkills.Contains(sk.Key))
            return (false, "已领悟该神技");
        if (p.Cultivation < sk.LearnCultivation) return (false, $"需要修为×{sk.LearnCultivation}");
        if (p.Insight < sk.LearnInsight) return (false, $"需要感悟×{sk.LearnInsight}");
        p.Cultivation -= sk.LearnCultivation;
        p.Insight -= sk.LearnInsight;
        state.LearnedDivineSkills.Add(sk.Key);
        ConstitutionStateHelper.Save(p, state);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"⚡领悟神技【{sk.Name}】！领域战斗+{sk.PowerBonusPercent}%");
    }

    private ConstitutionDef? FindConstitution(string key) =>
        config.Constitution.Constitutions.FirstOrDefault(c =>
            c.Key.Equals(key, StringComparison.OrdinalIgnoreCase) || c.Name == key);
}
