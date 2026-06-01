using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Abstractions.Admin;
using Xiuxian.Game.Abstractions.Gm;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.ExpeditionDungeons;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Gm;

public sealed class GmOpsService(
    XiuxianDbContext db,
    GameConfigStore config,
    IPlayerAdminService admin,
    ILogger<GmOpsService> logger) : IGmOpsService
{
    public static bool HasUnlimitedRun(PlayerEntity p, string runKey)
    {
        var flags = PlayerFlagsHelper.Load(p);
        return PlayerFlagsHelper.IsGm(p) || flags.GmUnlimitedRuns.Contains(runKey);
    }

    public static bool CanBypassBattlefieldSchedule(PlayerEntity p) =>
        PlayerFlagsHelper.IsGm(p) || PlayerFlagsHelper.Load(p).GmUnlimitedRuns.Contains(GmOpsConstants.RunBattlefield);

    public static int GetRunBonus(PlayerEntity p, string runKey) =>
        PlayerRunBonusHelper.GetTotalBonus(p, runKey);

    public async Task<(bool Ok, string Reply)> AdjustAttributeAsync(
        string gmWxId, string targetKey, string attrLabel, string mode, long value,
        CancellationToken cancellationToken = default)
    {
        var (ok, reply, target) = await RequireGmTargetAsync(gmWxId, targetKey, cancellationToken);
        if (!ok || target is null) return (ok, reply);
        if (!GmOpsConstants.AttributeKeys.TryGetValue(attrLabel, out var key))
            return (false, "❌未知属性，支持：生命/攻击/防御/命中/闪避/暴击/韧性/体质/力量/耐力/敏捷/潜能");

        var flags = PlayerFlagsHelper.Load(target);
        flags.GmAttributeAdjustments ??= new Dictionary<string, long>();
        ApplyNumericMode(flags.GmAttributeAdjustments, key, mode, value);
        PlayerFlagsHelper.Save(target, flags);
        await SaveAsync(target, cancellationToken);
        GmOpsAudit.Log(logger, gmWxId, "属性", target, $"{attrLabel} {mode} {value}");
        return (true, $"✅已对 {Display(target)} 设置 GM 属性【{attrLabel}】{mode} {value}，当前修正 {flags.GmAttributeAdjustments.GetValueOrDefault(key)}");
    }

    public async Task<(bool Ok, string Reply)> AdjustCombatPowerAsync(
        string gmWxId, string targetKey, string mode, long value,
        CancellationToken cancellationToken = default)
    {
        var (ok, reply, target) = await RequireGmTargetAsync(gmWxId, targetKey, cancellationToken);
        if (!ok || target is null) return (ok, reply);
        var flags = PlayerFlagsHelper.Load(target);
        flags.GmCombatPowerBonus = mode switch
        {
            "设置" => value,
            "增加" => flags.GmCombatPowerBonus + value,
            "减少" => flags.GmCombatPowerBonus - value,
            _ => flags.GmCombatPowerBonus
        };
        PlayerFlagsHelper.Save(target, flags);
        await SaveAsync(target, cancellationToken);
        GmOpsAudit.Log(logger, gmWxId, "战力", target, $"{mode} {value}");
        return (true, $"✅已对 {Display(target)} 设置 GM 战力加成 {flags.GmCombatPowerBonus}");
    }

    public async Task<(bool Ok, string Reply)> SetCultivationAsync(
        string gmWxId, string targetKey, string mode, long value,
        CancellationToken cancellationToken = default)
    {
        var (ok, reply, target) = await RequireGmTargetAsync(gmWxId, targetKey, cancellationToken);
        if (!ok || target is null) return (ok, reply);
        target.Cultivation = mode switch
        {
            "设置" => Math.Max(0, value),
            "增加" => Math.Max(0, target.Cultivation + value),
            "减少" => Math.Max(0, target.Cultivation - value),
            _ => target.Cultivation
        };
        await SaveAsync(target, cancellationToken);
        return (true, $"✅{Display(target)} 修为现为 {target.Cultivation:N0}");
    }

    public async Task<(bool Ok, string Reply)> SetLevelForTargetAsync(
        string gmWxId, string targetKey, int level,
        CancellationToken cancellationToken = default)
    {
        var (ok, reply, target) = await RequireGmTargetAsync(gmWxId, targetKey, cancellationToken);
        if (!ok || target is null) return (ok, reply);
        var flags = PlayerFlagsHelper.Load(target);
        var branchNote = "";
        if (level >= 361 && string.IsNullOrWhiteSpace(flags.RealmBranch))
        {
            flags.RealmBranch = "creator";
            flags.PendingAncestorChoice = false;
            PlayerFlagsHelper.Save(target, flags);
            branchNote = "\n⚠️361+ 已默认分支【创世祖神】，请确认。";
        }

        await SaveAsync(target, cancellationToken);
        var (setOk, msg) = await admin.SetLevelAsync(target.WxId, level, cancellationToken);
        return (setOk, msg + branchNote);
    }

    public async Task<(bool Ok, string Reply)> AdjustLifeSkillAsync(
        string gmWxId, string targetKey, string skillLabel, string mode, int value,
        CancellationToken cancellationToken = default)
    {
        var (ok, reply, target) = await RequireGmTargetAsync(gmWxId, targetKey, cancellationToken);
        if (!ok || target is null) return (ok, reply);
        if (!GmOpsConstants.LifeSkillKeys.TryGetValue(skillLabel, out var skill))
            return (false, "❌生活技能不存在，支持：采药/挖矿/锻造/钓鱼/炼丹");
        var max = Math.Max(1, config.LifeSkills.MaxSkillLevel);
        var flags = PlayerFlagsHelper.Load(target);
        int Level() => skill switch
        {
            "herb" => target.HerbLevel,
            "mine" => target.MineLevel,
            "forge" => target.ForgeLevel,
            "alchemy" => target.AlchemyLevel,
            "fishing" => flags.FishingLevel,
            _ => 1
        };
        void SetLevel(int lv)
        {
            lv = Math.Clamp(lv, 1, max);
            switch (skill)
            {
                case "herb": target.HerbLevel = lv; target.HerbExp = 0; break;
                case "mine": target.MineLevel = lv; target.MineExp = 0; break;
                case "forge": target.ForgeLevel = lv; target.ForgeExp = 0; break;
                case "alchemy": target.AlchemyLevel = lv; target.AlchemyExp = 0; break;
                case "fishing": flags.FishingLevel = lv; flags.FishingExp = 0; break;
            }
        }

        var next = mode switch
        {
            "设置" => value,
            "增加" => Level() + value,
            "减少" => Level() - value,
            _ => Level()
        };
        SetLevel(next);
        if (skill == "fishing")
            PlayerFlagsHelper.Save(target, flags);
        await SaveAsync(target, cancellationToken);
        var fishingNote = skill == "fishing" ? "（钓鱼收益公式待后续接入）" : "";
        return (true, $"✅{Display(target)} {skillLabel} 等级 {Level()}{fishingNote}");
    }

    public async Task<(bool Ok, string Reply)> AdjustRunCountAsync(
        string gmWxId, string targetKey, string runLabel, string mode, int value,
        CancellationToken cancellationToken = default)
    {
        if (!GmOpsConstants.TryParseRunKey(runLabel, out var runKey))
            return (false, "❌未知次数类型");
        var (ok, reply, target) = await RequireGmTargetAsync(gmWxId, targetKey, cancellationToken);
        if (!ok || target is null) return (ok, reply);
        var flags = PlayerFlagsHelper.Load(target);
        flags.GmRunCountAdjustments ??= new Dictionary<string, int>();
        ApplyIntMode(flags.GmRunCountAdjustments, runKey, mode, value);
        if (runKey is GmOpsConstants.RunNormalDungeon or GmOpsConstants.RunHardDungeon)
            ApplyDungeonTokenInventory(target, mode, value);
        if (runKey == GmOpsConstants.RunExpeditionDungeon)
            ApplyExpeditionDungeonBonus(target, mode, value);
        PlayerFlagsHelper.Save(target, flags);
        await SaveAsync(target, cancellationToken);
        GmOpsAudit.Log(logger, gmWxId, "次数", target, $"{runLabel} {mode} {value}");
        return (true, $"✅{Display(target)}【{runLabel}】GM 次数 {mode} {value}，加成 {flags.GmRunCountAdjustments.GetValueOrDefault(runKey)}");
    }

    public async Task<(bool Ok, string Reply)> SetUnlimitedRunsAsync(
        string gmWxId, string targetKey, string? runLabel, bool enable,
        CancellationToken cancellationToken = default)
    {
        var (ok, reply, target) = await RequireGmTargetAsync(gmWxId, targetKey, cancellationToken);
        if (!ok || target is null) return (ok, reply);
        var flags = PlayerFlagsHelper.Load(target);
        flags.GmUnlimitedRuns ??= [];
        if (!enable && (string.IsNullOrWhiteSpace(runLabel) || runLabel is "取消无限"))
        {
            flags.GmUnlimitedRuns.Clear();
            PlayerFlagsHelper.Save(target, flags);
            await SaveAsync(target, cancellationToken);
            GmOpsAudit.Log(logger, gmWxId, "取消无限", target, "全部");
            return (true, $"✅已取消 {Display(target)} 全部无限次数测试标记");
        }

        if (string.IsNullOrWhiteSpace(runLabel) || !GmOpsConstants.TryParseRunKey(runLabel, out var runKey))
            return (false, "❌未知次数类型");
        if (enable) flags.GmUnlimitedRuns.Add(runKey);
        else flags.GmUnlimitedRuns.Remove(runKey);
        PlayerFlagsHelper.Save(target, flags);
        await SaveAsync(target, cancellationToken);
        GmOpsAudit.Log(logger, gmWxId, enable ? "无限" : "关闭无限", target, runLabel ?? "");
        return (true, enable
            ? $"✅{Display(target)}【{runLabel}】已开启无限次数（GM 测试）"
            : $"✅{Display(target)}【{runLabel}】已关闭无限次数");
    }

    public async Task<(bool Ok, string Reply)> AdjustTianjiPointsAsync(
        string gmWxId, string targetKey, string mode, int amount,
        CancellationToken cancellationToken = default)
    {
        var (ok, reply, target) = await RequireGmTargetAsync(gmWxId, targetKey, cancellationToken);
        if (!ok || target is null) return (ok, reply);
        var flags = PlayerFlagsHelper.Load(target);
        flags.TianjiPoints = mode switch
        {
            "设置" => Math.Max(0, amount),
            "增加" => Math.Max(0, flags.TianjiPoints + amount),
            "减少" => Math.Max(0, flags.TianjiPoints - amount),
            _ => flags.TianjiPoints
        };
        PlayerFlagsHelper.Save(target, flags);
        await SaveAsync(target, cancellationToken);
        return (true, $"✅{Display(target)} 天机点 {flags.TianjiPoints}🪐");
    }

    private async Task<(bool Ok, string Reply, PlayerEntity? Target)> RequireGmTargetAsync(
        string gmWxId, string targetKey, CancellationToken ct)
    {
        var gm = await db.Players.FirstOrDefaultAsync(x => x.WxId == gmWxId, ct);
        if (gm is null) return (false, "请先【注册】。", null);
        if (!PlayerFlagsHelper.IsGm(gm)) return (false, "❌无 GM 权限。", null);
        var target = await ResolveTargetAsync(targetKey, ct) ?? gm;
        return (true, "", target);
    }

    private async Task<PlayerEntity?> ResolveTargetAsync(string key, CancellationToken ct)
    {
        key = key.Trim();
        if (key is "自己" or "我") return null;
        var byWx = await db.Players.FirstOrDefaultAsync(x => x.WxId == key, ct);
        if (byWx is not null) return byWx;
        return await db.Players.FirstOrDefaultAsync(x => x.NickName == key, ct);
    }

    private static void ApplyDungeonTokenInventory(PlayerEntity target, string mode, int value)
    {
        var inv = InventoryHelper.Parse(target.InventoryJson);
        var delta = mode switch
        {
            "增加" => value,
            "减少" => -value,
            "设置" => value - InventoryHelper.Get(inv, "fubenlingpai"),
            _ => 0
        };
        if (delta > 0) InventoryHelper.Add(inv, "fubenlingpai", delta);
        else if (delta < 0)
        {
            var need = -delta;
            if (InventoryHelper.Get(inv, "fubenlingpai") >= need)
                inv["fubenlingpai"] = InventoryHelper.Get(inv, "fubenlingpai") - need;
        }
        InventoryHelper.Save(target, inv);
    }

    private async Task SaveAsync(PlayerEntity target, CancellationToken ct)
    {
        target.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    private static void ApplyNumericMode(Dictionary<string, long> dict, string key, string mode, long value)
    {
        dict.TryGetValue(key, out var cur);
        var next = mode switch
        {
            "设置" => value,
            "增加" => cur + value,
            "减少" => cur - value,
            _ => cur
        };
        dict[key] = Math.Max(0, next);
    }

    private static void ApplyIntMode(Dictionary<string, int> dict, string key, string mode, int value)
    {
        dict.TryGetValue(key, out var cur);
        var next = mode switch
        {
            "设置" => value,
            "增加" => cur + value,
            "减少" => cur - value,
            _ => cur
        };
        dict[key] = Math.Max(0, next);
    }

    private static void ApplyExpeditionDungeonBonus(PlayerEntity target, string mode, int value)
    {
        var state = ExpeditionDungeonStateHelper.Load(target);
        ExpeditionDungeonStateHelper.EnsureWeekly(state);
        var cur = state.Normal.BonusWeeklyRuns;
        state.Normal.BonusWeeklyRuns = mode switch
        {
            "设置" => Math.Max(0, value),
            "增加" => Math.Max(0, cur + value),
            "减少" => Math.Max(0, cur - value),
            _ => cur
        };
        ExpeditionDungeonStateHelper.Save(target, state);
    }

    private static string Display(PlayerEntity p) => string.IsNullOrWhiteSpace(p.NickName) ? p.WxId : p.NickName!;
}
