using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.SpiritRoot;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Specialization;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.SpiritRoot;

public sealed class SpiritRootService(XiuxianDbContext db, GameConfigStore config) : ISpiritRootService
{
    public async Task<string> ShowSpiritRootAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var st = SpiritRootStateHelper.Load(p);
        var elem = st.WuxingElement is null
            ? "未选"
            : config.SpiritRoots.Elements.FirstOrDefault(e => e.Key == st.WuxingElement)?.Name ?? st.WuxingElement;
        var skills = (st.WuxingElement is null
                ? config.SpiritRoots.WuxingSkills
                : config.SpiritRoots.WuxingSkills.Where(s => s.Element == st.WuxingElement))
            .Select(s => $"·{s.Name} Lv.{st.WuxingSkillLevels.GetValueOrDefault(s.Key)}/{s.MaxLevel}");
        var variant = st.VariantKey is null
            ? "未觉醒异灵根"
            : $"{config.SpiritRoots.Variants.FirstOrDefault(v => v.Key == st.VariantKey)?.Name} Lv.{st.VariantSkillLevel}";
        return $"""
            =====🧙灵根🧙=====
            五行：{elem}（Lv.{config.SpiritRoots.WuxingMinLevel}+可选）
            {string.Join("\n", skills)}
            异灵根：{variant}（Lv.{config.SpiritRoots.VariantMinLevel}+）
            =================
            【选择灵根#jin/mu/shui/huo/tu】
            【学习灵根技能#key】【选择异灵根#lei/an/yang/bing/feng】
            """;
    }

    public async Task<(bool Ok, string Reply)> ChooseWuxingAsync(string wxId, string elementKey, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (p.Level < config.SpiritRoots.WuxingMinLevel) return (false, $"需要 Lv.{config.SpiritRoots.WuxingMinLevel}");
        var el = config.SpiritRoots.Elements.FirstOrDefault(e => e.Key.Equals(elementKey, StringComparison.OrdinalIgnoreCase) || e.Name == elementKey);
        if (el is null) return (false, "五行不存在");
        var st = SpiritRootStateHelper.Load(p);
        if (!string.IsNullOrEmpty(st.WuxingElement) && st.WuxingElement != el.Key)
            return (false, "已选五行，更换将清空灵根技能（暂未开放）");
        st.WuxingElement = el.Key;
        SpiritRootStateHelper.Save(p, st);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"🌿选定【{el.Name}】灵根！克{config.SpiritRoots.Elements.First(x => x.Key == el.Counter).Name} 被{config.SpiritRoots.Elements.First(x => x.Key == el.CounteredBy).Name}克");
    }

    public async Task<(bool Ok, string Reply)> LearnWuxingSkillAsync(string wxId, string skillKey, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var st = SpiritRootStateHelper.Load(p);
        if (st.WuxingElement is null) return (false, "请先【选择灵根】");
        var sk = config.SpiritRoots.WuxingSkills.FirstOrDefault(s =>
            s.Key.Equals(skillKey, StringComparison.OrdinalIgnoreCase) || s.Name == skillKey);
        if (sk is null || sk.Element != st.WuxingElement) return (false, "技能不存在或不属于当前灵根");
        var lv = st.WuxingSkillLevels.GetValueOrDefault(sk.Key);
        if (lv >= sk.MaxLevel) return (false, "已满级");
        if (p.Cultivation < sk.LearnCultivation * (lv + 1)) return (false, "修为不足");
        if (p.Insight < sk.LearnInsight * (lv + 1)) return (false, "感悟不足");
        p.Cultivation -= sk.LearnCultivation * (lv + 1);
        p.Insight -= sk.LearnInsight * (lv + 1);
        st.WuxingSkillLevels[sk.Key] = lv + 1;
        SpiritRootStateHelper.Save(p, st);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"✨【{sk.Name}】Lv.{lv + 1}");
    }

    public async Task<(bool Ok, string Reply)> ChooseVariantAsync(string wxId, string variantKey, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (p.Level < config.SpiritRoots.VariantMinLevel) return (false, $"需要 Lv.{config.SpiritRoots.VariantMinLevel}（昆仑线）");
        var v = config.SpiritRoots.Variants.FirstOrDefault(x =>
            x.Key.Equals(variantKey, StringComparison.OrdinalIgnoreCase) || x.Name == variantKey);
        if (v is null) return (false, ZhengfaTexts.VariantRootFormatError);
        var st = SpiritRootStateHelper.Load(p);
        if (!string.IsNullOrEmpty(st.VariantKey) && st.VariantKey != v.Key)
            return (false, "已选异灵根");
        if (st.VariantSkillLevel > 0) return (false, "已觉醒异灵根技能");
        if (p.Cultivation < config.SpiritRoots.VariantLearnCultivation) return (false, "修为不足");
        if (p.Insight < config.SpiritRoots.VariantLearnInsight) return (false, "感悟不足");
        p.Cultivation -= config.SpiritRoots.VariantLearnCultivation;
        p.Insight -= config.SpiritRoots.VariantLearnInsight;
        st.VariantKey = v.Key;
        st.VariantSkillLevel = config.SpiritRoots.VariantBaseLevel;
        st.VariantAptitude = new Dictionary<string, int>
        {
            ["lei"] = Random.Shared.Next(0, 30),
            ["feng"] = Random.Shared.Next(0, 30),
            ["yang"] = Random.Shared.Next(0, 30),
            ["bing"] = Random.Shared.Next(0, 30),
            ["an"] = Random.Shared.Next(0, 30)
        };
        st.VariantAptitude[v.Key] = 90;
        var levels = SkillStateHelper.LoadLevels(p);
        levels[v.SkillKey] = Math.Max(1, levels.GetValueOrDefault(v.SkillKey));
        SkillStateHelper.SaveLevels(p, levels);
        SpiritRootStateHelper.Save(p, st);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"⚡觉醒异灵根【{v.Name}】·{v.SkillName} Lv.{st.VariantSkillLevel}");
    }

    public async Task<(bool Ok, string Reply)> ChooseBasicSeriesAsync(string wxId, string seriesKey, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var flags = PlayerFlagsHelper.Load(p);
        if (flags.BasicRootChosen) return (false, "已选择基础灵根，91级后可【选择变异灵根#雷】等");
        var key = ParseBasicElement(seriesKey);
        if (key is null) return (false, "❌请选择金/木/水/火/土系，如【选择基础灵根#土系】");
        var el = config.SpiritRoots.Elements.FirstOrDefault(e => e.Key == key);
        if (el is null) return (false, ZhengfaTexts.RegisterFormatError);
        var st = SpiritRootStateHelper.Load(p);
        st.WuxingElement = el.Key;
        var skill = config.SpiritRoots.WuxingSkills.FirstOrDefault(s => s.Element == el.Key);
        if (skill is not null)
        {
            st.WuxingSkillLevels[skill.Key] = 1;
            var levels = SkillStateHelper.LoadLevels(p);
            levels[skill.Key] = 1;
            SkillStateHelper.SaveLevels(p, levels);
        }
        SpiritRootStateHelper.Save(p, st);
        flags.BasicRootChosen = true;
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        var skillName = skill?.Name ?? "基础战诀";
        return (true, $"""
            🎉已选择{el.Name}系灵根！获得{el.Name}系灵根技能{skillName}！
            🎉91级开启异灵根变异，发送【选择变异灵根#系列】，获得更强大的仙力！
            """);
    }

    public async Task<string> ShowVariantSpiritRootAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var st = SpiritRootStateHelper.Load(p);
        var apt = st.VariantAptitude ?? new Dictionary<string, int>();
        int Get(string k) => apt.GetValueOrDefault(k);
        var current = st.VariantKey is null
            ? "未选"
            : config.SpiritRoots.Variants.FirstOrDefault(v => v.Key == st.VariantKey)?.Name + "灵根";
        return $"""
            ====🧙变异灵根🧙====
            雷系资质：{Get("lei")}
            风系资质：{Get("feng")}
            阳系资质：{Get("yang")}
            冰系资质：{Get("bing")}
            暗系资质：{Get("an")}
            🔱当前：{current}
            =================
            【选择变异灵根#雷】等（需 Lv.{config.SpiritRoots.VariantMinLevel}+）
            【查看技能】战斗冷却界面
            """;
    }

    public async Task<(bool Ok, string Reply)> ChooseVariantSeriesAsync(string wxId, string seriesKey, CancellationToken ct = default)
    {
        var key = ParseVariant(seriesKey, config);
        if (key is null) return (false, ZhengfaTexts.VariantRootFormatError);
        var (ok, reply) = await ChooseVariantAsync(wxId, key, ct);
        if (!ok) return (false, reply);
        return (true, $"""
            {reply}
            发送【查看变异灵根】可看资质
            发送【技能】查看技能冷却界面
            """);
    }

    private static string? ParseBasicElement(string raw)
    {
        raw = raw.Trim().TrimEnd('系', '灵', '根');
        return raw.ToLowerInvariant() switch
        {
            "金" or "jin" => "jin",
            "木" or "mu" => "mu",
            "水" or "shui" => "shui",
            "火" or "huo" => "huo",
            "土" or "tu" => "tu",
            _ => null
        };
    }

    private static string? ParseVariant(string raw, GameConfigStore cfg)
    {
        raw = raw.Trim().TrimEnd('系');
        return raw switch
        {
            "雷" or "lei" => "lei",
            "暗" or "an" => "an",
            "阳" or "yang" => "yang",
            "冰" or "bing" => "bing",
            "风" or "feng" => "feng",
            _ => cfg.SpiritRoots.Variants.Any(v => v.Key.Equals(raw, StringComparison.OrdinalIgnoreCase)) ? raw : null
        };
    }
}
