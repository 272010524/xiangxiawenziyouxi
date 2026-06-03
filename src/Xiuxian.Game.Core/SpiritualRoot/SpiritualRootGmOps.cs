using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Gm;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.SpiritualRoot;

public sealed class SpiritualRootGmOps(
    XiuxianDbContext db,
    GameConfigStore config,
    ILogger<SpiritualRootGmOps> logger)
{
    public async Task<(bool Ok, string Reply)> AdjustRootAsync(
        string gmWxId, string targetKey, string action, string? rootArg, CancellationToken ct)
    {
        if (!config.IsSpiritualRootGameplayActive)
            return (false, "❌灵根玩法配置未激活");
        var (ok, reply, _, target) = await RequireGmTargetAsync(gmWxId, targetKey, ct);
        if (!ok || target is null) return (ok, reply);
        var flags = PlayerFlagsHelper.Load(target);
        var st = SpiritualRootGameplayStateHelper.Load(flags);
        switch (action)
        {
            case "清除":
                st.BaseRoot = null;
                st.MutatedRoot = null;
                st.ActiveRootType = "";
                st.BaseRootLocked = false;
                st.LearnedSkills.Clear();
                st.SkillLevels.Clear();
                st.SkillExp.Clear();
                break;
            case "基础":
                if (string.IsNullOrWhiteSpace(rootArg))
                    return (false, "❌请指定灵根，如：金/木/水/火/土");
                var baseId = SpiritualRootGameplayService.ParseBaseRootId(rootArg);
                if (baseId is null) return (false, "❌基础灵根无效");
                st.BaseRoot = baseId;
                st.ActiveRootType = st.MutatedRoot is null ? "base" : st.ActiveRootType;
                st.BaseRootLocked = true;
                break;
            case "变异":
                if (string.IsNullOrWhiteSpace(rootArg))
                    return (false, "❌请指定灵根，如：雷/风/冰/阳/暗");
                var varId = SpiritualRootGameplayService.ParseVariantRootId(rootArg);
                if (varId is null) return (false, "❌变异灵根无效");
                st.MutatedRoot = varId;
                st.ActiveRootType = "variant";
                break;
            case "解锁基础":
                st.BaseRootLocked = false;
                break;
            default:
                return (false, "❌动作须为：清除/基础/变异/解锁基础");
        }
        SpiritualRootGameplayStateHelper.Touch(st);
        PlayerFlagsHelper.Save(target, flags);
        target.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        GmOpsAudit.Log(logger, gmWxId, "灵根", target, $"{action} {rootArg}");
        return (true, $"✅{Display(target)} 灵根已更新（基础:{st.BaseRoot ?? "无"} 变异:{st.MutatedRoot ?? "无"}）");
    }

    public async Task<(bool Ok, string Reply)> AdjustAptitudeAsync(
        string gmWxId, string targetKey, string mode, int value, CancellationToken ct)
    {
        if (!config.IsSpiritualRootGameplayActive)
            return (false, "❌灵根玩法配置未激活");
        var (ok, reply, _, target) = await RequireGmTargetAsync(gmWxId, targetKey, ct);
        if (!ok || target is null) return (ok, reply);
        var max = config.SpiritualSkillProgression.Aptitude.MaxPoints;
        var flags = PlayerFlagsHelper.Load(target);
        var st = SpiritualRootGameplayStateHelper.Load(flags);
        st.RootAptitude = mode switch
        {
            "增加" => Math.Min(max, st.RootAptitude + value),
            "减少" => Math.Max(0, st.RootAptitude - value),
            "设置" => Math.Clamp(value, 0, max),
            _ => st.RootAptitude
        };
        if (mode is not ("增加" or "减少" or "设置"))
            return (false, "❌动作须为：增加/减少/设置");
        SpiritualRootGameplayStateHelper.Touch(st);
        PlayerFlagsHelper.Save(target, flags);
        target.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        GmOpsAudit.Log(logger, gmWxId, "资质", target, $"{mode} {value}");
        return (true, $"✅{Display(target)} 灵根资质现为 {st.RootAptitude}/{max}");
    }

    public async Task<(bool Ok, string Reply)> AdjustSkillAsync(
        string gmWxId, string targetKey, string skillArg, string mode, int value, CancellationToken ct)
    {
        if (!config.IsSpiritualRootGameplayActive)
            return (false, "❌灵根玩法配置未激活");
        var (ok, reply, _, target) = await RequireGmTargetAsync(gmWxId, targetKey, ct);
        if (!ok || target is null) return (ok, reply);
        var sk = config.SpiritualRootSkills.Skills.FirstOrDefault(s =>
            s.SkillKey.Equals(skillArg, StringComparison.OrdinalIgnoreCase)
            || s.DisplayName.Equals(skillArg, StringComparison.OrdinalIgnoreCase));
        if (sk is null) return (false, "❌技能不存在");
        var flags = PlayerFlagsHelper.Load(target);
        var st = SpiritualRootGameplayStateHelper.Load(flags);
        var maxLv = config.SpiritualSkillProgression.Proficiency.MaxLevel;
        mode = mode switch
        {
            "学习" => "学会",
            "清空" => "清除",
            "熟练度" => "等级",
            _ => mode
        };
        switch (mode)
        {
            case "学会":
                st.LearnedSkills.Add(sk.SkillKey);
                st.SkillLevels.TryAdd(sk.SkillKey, 1);
                st.SkillExp.TryAdd(sk.SkillKey, 0);
                break;
            case "清除":
                st.LearnedSkills.Remove(sk.SkillKey);
                st.SkillLevels.Remove(sk.SkillKey);
                st.SkillExp.Remove(sk.SkillKey);
                break;
            case "等级":
                if (!st.LearnedSkills.Contains(sk.SkillKey))
                    st.LearnedSkills.Add(sk.SkillKey);
                st.SkillLevels[sk.SkillKey] = Math.Clamp(value, 1, maxLv);
                break;
            case "经验":
                if (!st.LearnedSkills.Contains(sk.SkillKey))
                    st.LearnedSkills.Add(sk.SkillKey);
                st.SkillExp[sk.SkillKey] = Math.Max(0, value);
                break;
            default:
                return (false, "❌动作须为：学会/清除/等级/经验");
        }
        SpiritualRootGameplayStateHelper.Touch(st);
        PlayerFlagsHelper.Save(target, flags);
        target.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        GmOpsAudit.Log(logger, gmWxId, "技能", target, $"{sk.DisplayName} {mode} {value}");
        var lv = st.SkillLevels.GetValueOrDefault(sk.SkillKey);
        var exp = st.SkillExp.GetValueOrDefault(sk.SkillKey);
        return (true, $"✅{Display(target)} 【{sk.DisplayName}】Lv.{lv} 经验{exp}");
    }

    private async Task<(bool Ok, string Reply, PlayerEntity? Gm, PlayerEntity? Target)> RequireGmTargetAsync(
        string gmWxId, string targetKey, CancellationToken ct)
    {
        var gm = await db.Players.FirstOrDefaultAsync(x => x.WxId == gmWxId, ct);
        if (gm is null || !PlayerFlagsHelper.IsGm(gm)) return (false, "❌无 GM 权限", null, null);
        var target = await ResolveTargetAsync(targetKey, ct) ?? gm;
        return (true, "", gm, target);
    }

    private async Task<PlayerEntity?> ResolveTargetAsync(string key, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(key) || key is "自己" or "self")
            return null;
        if (long.TryParse(key, out var uid))
            return await db.Players.FirstOrDefaultAsync(x => x.Id == uid, ct);
        return await db.Players.FirstOrDefaultAsync(x => x.WxId == key || x.NickName == key, ct);
    }

    private static string Display(PlayerEntity p) => p.NickName ?? p.WxId;
}
