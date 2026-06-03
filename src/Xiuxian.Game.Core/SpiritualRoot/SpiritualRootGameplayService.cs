using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.SpiritRoot;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.SpiritualRoot;

public sealed class SpiritualRootGameplayService(XiuxianDbContext db, GameConfigStore config) : ISpiritualRootGameplayService
{
    public async Task<string> ShowRootAsync(string wxId, CancellationToken ct = default)
    {
        if (!config.IsSpiritualRootGameplayActive)
            return "❌灵根玩法配置未激活";
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var flags = PlayerFlagsHelper.Load(p);
        var st = SpiritualRootGameplayStateHelper.Load(flags);
        var activeId = SpiritualRootGameplayStateHelper.ActiveRootId(st);
        var activeRoot = activeId is null
            ? null
            : config.SpiritualRootsGameplay.Roots.FirstOrDefault(r => r.RootId == activeId);
        var showBase = st.MutatedRoot is null || !config.SpiritualRootsGameplay.Rules.HideBaseWhenVariant;
        var baseRoot = showBase && st.BaseRoot is not null
            ? config.SpiritualRootsGameplay.Roots.FirstOrDefault(r => r.RootId == st.BaseRoot)
            : null;
        var variantRoot = st.MutatedRoot is not null
            ? config.SpiritualRootsGameplay.Roots.FirstOrDefault(r => r.RootId == st.MutatedRoot)
            : null;
        var restraintLines = FormatRestraintSummary();
        var aptitudeMax = config.SpiritualSkillProgression.Aptitude.MaxPoints;
        var aptitudeBonus = AptitudeBonusPercent(st.RootAptitude);
        return $"""
            =====🧙灵根(27A)🧙=====
            当前：{(activeRoot?.DisplayName ?? "未选")} [{st.ActiveRootType switch { "variant" => "变异", "base" => "基础", _ => "—" }}]
            {(showBase ? $"基础灵根：{baseRoot?.DisplayName ?? "未选"}" : "基础灵根：已被变异覆盖")}
            变异灵根：{variantRoot?.DisplayName ?? "未觉醒"}
            灵根资质：{st.RootAptitude}/{aptitudeMax}（+{aptitudeBonus}% 技能增幅·展示）
            已学技能：{st.LearnedSkills.Count} 个
            ---克制链(只读·未接战斗)---
            {restraintLines}
            =================
            【选择基础灵根#金系】【选择变异灵根#雷系】
            【查看技能】【学习技能#技能名】
            """;
    }

    public async Task<(bool Ok, string Reply)> ChooseBaseRootAsync(string wxId, string seriesKey, CancellationToken ct = default)
    {
        if (!config.IsSpiritualRootGameplayActive)
            return (false, "❌灵根玩法配置未激活");
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var flags = PlayerFlagsHelper.Load(p);
        var st = SpiritualRootGameplayStateHelper.Load(flags);
        if (st.MutatedRoot is not null)
            return (false, "❌已觉醒变异灵根，无法再选基础灵根");
        if (st.BaseRootLocked && st.BaseRoot is not null)
            return (false, "❌已选择基础灵根，91级后可【选择变异灵根#雷系】");
        var rootId = ParseBaseRootId(seriesKey);
        if (rootId is null)
            return (false, "❌请选择金/木/水/火/土系，如【选择基础灵根#土系】");
        var root = config.SpiritualRootsGameplay.Roots.FirstOrDefault(r =>
            r.RootId == rootId && string.Equals(r.Type, "base", StringComparison.OrdinalIgnoreCase));
        if (root is null) return (false, "❌灵根不存在");
        if (p.Level < root.UnlockLevel)
            return (false, $"❌需要 Lv.{root.UnlockLevel}+");
        st.BaseRoot = rootId;
        st.ActiveRootType = "base";
        st.BaseRootLocked = true;
        AutoLearnRootSkills(st, rootId, p.Level);
        SpiritualRootGameplayStateHelper.Touch(st);
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        var skill = config.SpiritualRootSkills.Skills.FirstOrDefault(s => s.RootId == rootId && s.UnlockLevel <= p.Level);
        var skillName = skill?.DisplayName ?? "基础战诀";
        return (true, $"""
            🎉已选择{root.DisplayName}灵根！获得{root.DisplayName}灵根技能{skillName}！
            🎉91级开启异灵根变异，发送【选择变异灵根#雷系】，获得更强大的仙力！
            """);
    }

    public async Task<(bool Ok, string Reply)> ChooseVariantRootAsync(string wxId, string seriesKey, CancellationToken ct = default)
    {
        if (!config.IsSpiritualRootGameplayActive)
            return (false, "❌灵根玩法配置未激活");
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var minLevel = config.SpiritualRootsGameplay.Rules.VariantSelectLevel;
        if (p.Level < minLevel)
            return (false, $"❌需要 Lv.{minLevel}+ 才能选择变异灵根");
        var rootId = ParseVariantRootId(seriesKey);
        if (rootId is null)
            return (false, ZhengfaTexts.VariantRootFormatError);
        var root = config.SpiritualRootsGameplay.Roots.FirstOrDefault(r =>
            r.RootId == rootId && string.Equals(r.Type, "variant", StringComparison.OrdinalIgnoreCase));
        if (root is null) return (false, ZhengfaTexts.VariantRootFormatError);
        var flags = PlayerFlagsHelper.Load(p);
        var st = SpiritualRootGameplayStateHelper.Load(flags);
        if (st.MutatedRoot is not null && st.MutatedRoot != rootId)
            return (false, "❌已选变异灵根，不可更换");
        st.MutatedRoot = rootId;
        st.ActiveRootType = "variant";
        AutoLearnRootSkills(st, rootId, p.Level);
        SpiritualRootGameplayStateHelper.Touch(st);
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        var skill1 = config.SpiritualRootSkills.Skills.FirstOrDefault(s =>
            s.RootId == rootId && s.UnlockLevel <= p.Level);
        return (true, $"""
            ⚡觉醒变异灵根【{root.DisplayName}】！
            {(skill1 is not null ? $"已解锁【{skill1.DisplayName}】" : "")}
            发送【查看灵根】可看详情 · 【技能】查看增幅
            """);
    }

    public async Task<string> ShowSkillsAsync(string wxId, CancellationToken ct = default)
    {
        if (!config.IsSpiritualRootGameplayActive)
            return "❌灵根玩法配置未激活";
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var flags = PlayerFlagsHelper.Load(p);
        var st = SpiritualRootGameplayStateHelper.Load(flags);
        var activeId = SpiritualRootGameplayStateHelper.ActiveRootId(st);
        if (activeId is null)
            return "❌请先【选择基础灵根#土系】";
        var hideBase = st.MutatedRoot is not null && config.SpiritualRootsGameplay.Rules.HideBaseWhenVariant;
        var lines = new List<string>();
        foreach (var skillKey in st.LearnedSkills.OrderBy(k => k))
        {
            var sk = config.SpiritualRootSkills.Skills.FirstOrDefault(s => s.SkillKey == skillKey);
            if (sk is null) continue;
            if (hideBase && sk.RootId == st.BaseRoot) continue;
            if (sk.RootId != activeId && sk.RootId != st.MutatedRoot && sk.RootId != st.BaseRoot) continue;
            lines.Add(FormatSkillLine(st, sk));
        }
        if (lines.Count == 0)
            lines.Add("·暂无已学技能，发送【学习技能#技能名】");
        var aptitudeBonus = AptitudeBonusPercent(st.RootAptitude);
        return $"""
            =====📜技能增幅(27A·展示)=====
            公式：基础倍率 + 熟练度 + 资质（未接战斗结算）
            ⚠️当前版本暂未接入实战伤害
            灵根资质：{st.RootAptitude}（+{aptitudeBonus}%）
            {string.Join("\n", lines)}
            =================
            【学习技能#技能名】
            """;
    }

    public async Task<(bool Ok, string Reply)> LearnSkillAsync(string wxId, string skillNameOrKey, CancellationToken ct = default)
    {
        if (!config.IsSpiritualRootGameplayActive)
            return (false, "❌灵根玩法配置未激活");
        if (string.IsNullOrWhiteSpace(skillNameOrKey))
            return (false, "用法：【学习技能#技能名】");
        if (IsDivineSkillName(skillNameOrKey))
            return (false, "神技学习后续开放");
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var flags = PlayerFlagsHelper.Load(p);
        var st = SpiritualRootGameplayStateHelper.Load(flags);
        var activeId = SpiritualRootGameplayStateHelper.ActiveRootId(st);
        if (activeId is null)
            return (false, "❌请先【选择基础灵根#土系】");
        var sk = FindSkill(skillNameOrKey);
        if (sk is null) return (false, "❌技能不存在");
        if (sk.RootId != activeId)
            return (false, "❌该技能不属于当前灵根");
        if (p.Level < sk.UnlockLevel)
            return (false, $"❌需要 Lv.{sk.UnlockLevel}+ 才能学习【{sk.DisplayName}】");
        if (st.LearnedSkills.Contains(sk.SkillKey))
            return (false, $"❌已学习【{sk.DisplayName}】");
        st.LearnedSkills.Add(sk.SkillKey);
        st.SkillLevels.TryAdd(sk.SkillKey, 1);
        st.SkillExp.TryAdd(sk.SkillKey, 0);
        SpiritualRootGameplayStateHelper.Touch(st);
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"✨学会【{sk.DisplayName}】！发送【技能】查看增幅详情");
    }

    private void AutoLearnRootSkills(SpiritualRootGameplayState st, string rootId, int playerLevel)
    {
        foreach (var sk in config.SpiritualRootSkills.Skills.Where(s => s.RootId == rootId && s.UnlockLevel <= playerLevel))
        {
            st.LearnedSkills.Add(sk.SkillKey);
            st.SkillLevels.TryAdd(sk.SkillKey, 1);
            st.SkillExp.TryAdd(sk.SkillKey, 0);
        }
    }

    private string FormatSkillLine(SpiritualRootGameplayState st, SpiritualRootSkillDef sk)
    {
        var lv = st.SkillLevels.GetValueOrDefault(sk.SkillKey, 1);
        var exp = st.SkillExp.GetValueOrDefault(sk.SkillKey);
        var profBonus = ProficiencyBonusPercent(lv);
        var aptBonus = AptitudeBonusPercent(st.RootAptitude);
        var total = sk.BaseDamagePercent + profBonus + aptBonus;
        var cost = ResolveCost(sk.CostKey);
        return $"·{sk.DisplayName} Lv.{lv} 经验{exp} | 基础{sk.BaseDamagePercent}%+熟练{profBonus}%+资质{aptBonus}%={total}% | 灵力{cost}(展示)";
    }

    private int ProficiencyBonusPercent(int level)
    {
        var prof = config.SpiritualSkillProgression.Proficiency;
        if (prof.MaxLevel <= 0) return 0;
        var clamped = Math.Clamp(level, 0, prof.MaxLevel);
        return clamped * prof.MaxBonusPercent / prof.MaxLevel;
    }

    private int AptitudeBonusPercent(int aptitude)
    {
        var apt = config.SpiritualSkillProgression.Aptitude;
        var clamped = Math.Clamp(aptitude, 0, apt.MaxPoints);
        return clamped / 10 * apt.BonusPer10PointsPercent;
    }

    private int ResolveCost(string costKey) => costKey switch
    {
        "elementBaseSkill" => config.SpiritualSkillCosts.SpiritPowerCost.ElementBaseSkill,
        "variantPrimarySkill" => config.SpiritualSkillCosts.SpiritPowerCost.VariantPrimarySkill,
        "divineLowTier" => config.SpiritualSkillCosts.SpiritPowerCost.DivineLowTier,
        "divineMidTier" => config.SpiritualSkillCosts.SpiritPowerCost.DivineMidTier,
        "divineHighTier" => config.SpiritualSkillCosts.SpiritPowerCost.DivineHighTier,
        _ => 0
    };

    private SpiritualRootSkillDef? FindSkill(string raw)
    {
        raw = raw.Trim();
        return config.SpiritualRootSkills.Skills.FirstOrDefault(s =>
            s.SkillKey.Equals(raw, StringComparison.OrdinalIgnoreCase)
            || s.DisplayName.Equals(raw, StringComparison.OrdinalIgnoreCase));
    }

    private bool IsDivineSkillName(string raw)
    {
        var divine = config.SpiritualRootSkills.DivineSkills;
        if (divine is null) return false;
        raw = raw.Trim();
        if (divine.MidTier?.Names.Any(n => n.Equals(raw, StringComparison.OrdinalIgnoreCase)) == true)
            return true;
        if (divine.HighTier?.ByConstitution.Values.Any(v =>
                v is not null && v.Equals(raw, StringComparison.OrdinalIgnoreCase)) == true)
            return true;
        return divine.HighTier?.Names.Any(n => n.Equals(raw, StringComparison.OrdinalIgnoreCase)) == true;
    }

    private string FormatRestraintSummary()
    {
        var fe = config.SpiritualRootRestraints.FiveElement;
        var va = config.SpiritualRootRestraints.Variant;
        var feChain = string.Join("→", fe.Chain.Select(c => RootDisplay(c.Attacker)));
        var vaChain = string.Join("→", va.Chain.Select(c => RootDisplay(c.Attacker)));
        return $"""
            五行({fe.Layer}+{fe.Percent}%·平A+技能)：{feChain}
            变异({va.Layer}+{va.Percent}%·平A+技能)：{vaChain}
            """;
    }

    private string RootDisplay(string rootId) =>
        config.SpiritualRootsGameplay.Roots.FirstOrDefault(r => r.RootId == rootId)?.DisplayName
        ?? rootId;

    internal static string? ParseBaseRootId(string raw)
    {
        raw = raw.Trim().TrimEnd('系', '灵', '根');
        return raw.ToLowerInvariant() switch
        {
            "金" or "jin" or "metal" => "metal",
            "木" or "mu" or "wood" => "wood",
            "水" or "shui" or "water" => "water",
            "火" or "huo" or "fire" => "fire",
            "土" or "tu" or "earth" => "earth",
            _ => null
        };
    }

    internal static string? ParseVariantRootId(string raw)
    {
        raw = raw.Trim().TrimEnd('系', '灵', '根');
        return raw.ToLowerInvariant() switch
        {
            "雷" or "lei" or "thunder" => "thunder",
            "暗" or "an" or "dark" => "dark",
            "阳" or "yang" => "yang",
            "冰" or "bing" or "ice" => "ice",
            "风" or "feng" or "wind" => "wind",
            _ => null
        };
    }
}
