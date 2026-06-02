using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Abstractions.Admin;
using Xiuxian.Game.Abstractions.Endgame;
using Xiuxian.Game.Abstractions.Gm;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Battlefield;
using Xiuxian.Game.Core.Combat;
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
    IEndgameService endgame,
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

    public async Task<(bool Ok, string Reply)> GmLevelUpAsync(
        string gmWxId, string targetKey, int count, string? realmBranchLabel,
        CancellationToken cancellationToken = default)
    {
        var (ok, reply, target) = await RequireGmTargetAsync(gmWxId, targetKey, cancellationToken);
        if (!ok || target is null) return (ok, reply);
        if (count < 1) count = 1;
        if (count > 100) return (false, "❌单次最多升级 100 级");

        var flags = PlayerFlagsHelper.Load(target);
        if (!string.IsNullOrWhiteSpace(realmBranchLabel))
        {
            if (!TryParseRealmBranch(realmBranchLabel, out var branch))
                return (false, "❌分支须为 创世祖神 或 灭世祖魔");
            flags.RealmBranch = branch;
            flags.PendingAncestorChoice = false;
            PlayerFlagsHelper.Save(target, flags);
        }

        var lines = new List<string>();
        for (var i = 0; i < count; i++)
        {
            var maxLevel = await endgame.GetMaxLevelAsync(target.WxId, cancellationToken);
            if (target.Level >= maxLevel)
            {
                if (target.Level >= 360 && string.IsNullOrWhiteSpace(flags.RealmBranch))
                    return (false, "❌360 级需先择道：【GM升级#玩家#1#创世祖神】或【灭世祖魔】");
                lines.Add($"已达等级上限 Lv.{target.Level}");
                break;
            }

            if (!RealmAscensionHelper.TryGateLevelUp(config, target, flags, out var gateReply, out var pendingAncestor))
            {
                if (pendingAncestor) PlayerFlagsHelper.Save(target, flags);
                return (false, gateReply ?? "❌无法升级");
            }

            var oldLevel = target.Level;
            var oldStats = AttributeCalculator.CalcCombatStats(target, config);
            var oldPower = AttributeCalculator.CalcCombatPower(oldStats.Hp, oldStats.Atk, oldStats.Def, oldStats.Hit, oldStats.Dodge, oldStats.Crit, oldStats.Res)
                             + AttributeCalculator.GetGmCombatPowerBonus(target);

            target.Level++;
            RealmAscensionHelper.ApplyAfterLevelUp(config, target, oldLevel);
            var grant = LevelGrowthService.ApplyForLevel(config, target, flags, target.Level);
            PlayerFlagsHelper.Save(target, flags);

            var newStats = AttributeCalculator.CalcCombatStats(target, config);
            var newPower = AttributeCalculator.CalcCombatPower(newStats.Hp, newStats.Atk, newStats.Def, newStats.Hit, newStats.Dodge, newStats.Crit, newStats.Res)
                             + AttributeCalculator.GetGmCombatPowerBonus(target);
            lines.Add($"""
                Lv.{oldLevel}→{target.Level} {target.RealmName}
                {LevelGrowthService.FormatGrantMessage(grant).TrimEnd()}
                战力 {oldPower:N0}→{newPower:N0}
                """);
        }

        await SaveAsync(target, cancellationToken);
        GmOpsAudit.Log(logger, gmWxId, "升级", target, $"×{count}");
        return (true, $"✅{Display(target)} GM 升级完成\n" + string.Join("\n---\n", lines));
    }

    public async Task<(bool Ok, string Reply)> SetBattlefieldRankAsync(
        string gmWxId, string targetKey, string rankSpec, int? stage, int? stars,
        CancellationToken cancellationToken = default)
    {
        var (ok, reply, target) = await RequireGmTargetAsync(gmWxId, targetKey, cancellationToken);
        if (!ok || target is null) return (ok, reply);
        var rank = ResolveBattlefieldRank(rankSpec);
        if (rank is null) return (false, "❌段位不存在");

        var st = stage ?? 1;
        var star = stars ?? 0;
        if (st < 1 || st > rank.MaxStage)
            return (false, $"❌阶须在 1–{rank.MaxStage}");
        var maxStars = rank.UseStage ? rank.StarsPerStage : rank.StarsPerStage;
        if (star < 0 || star > maxStars)
            return (false, $"❌星须在 0–{maxStars}");

        if (rank.StarsFrozen)
        {
            star = Math.Clamp(star, 1, 1);
            st = 1;
        }

        target.BattlefieldRankId = rank.Id;
        target.BattlefieldStage = rank.UseStage ? st : 1;
        target.BattlefieldStars = rank.StarsFrozen ? Math.Max(1, star) : Math.Max(rank.UseStage ? 0 : 1, star);
        BattlefieldStateHelper.EnsureDefaults(target);
        await SaveAsync(target, cancellationToken);
        GmOpsAudit.Log(logger, gmWxId, "战场段位", target, $"{rank.Name} {st}阶{star}星");
        return (true, $"✅{Display(target)} 战场段位已设为【{rank.Name}】{target.BattlefieldStage}阶{target.BattlefieldStars}星");
    }

    public async Task<(bool Ok, string Reply)> ConfigureBattlefieldRewardTestAsync(
        string gmWxId, string targetKey, string rewardKind, string action,
        CancellationToken cancellationToken = default)
    {
        var (ok, reply, target) = await RequireGmTargetAsync(gmWxId, targetKey, cancellationToken);
        if (!ok || target is null) return (ok, reply);
        var aux = BattlefieldStateHelper.LoadAux(target);
        var kind = rewardKind.Trim();
        var act = action.Trim();

        switch (act)
        {
            case "无限":
                if (kind is "周奖励" or "全部") aux.GmUnlimitedWeeklyReward = true;
                if (kind is "赛季奖励" or "全部") aux.GmUnlimitedSeasonReward = true;
                break;
            case "取消无限":
                if (kind is "周奖励" or "全部") aux.GmUnlimitedWeeklyReward = false;
                if (kind is "赛季奖励" or "全部") aux.GmUnlimitedSeasonReward = false;
                break;
            case "重置":
                if (kind is "周奖励" or "全部") aux.WeeklyClaimIsoWeek = null;
                if (kind is "赛季奖励" or "全部") aux.SeasonClaimSeasonKey = null;
                break;
            default:
                return (false, "❌动作须为 无限 / 取消无限 / 重置");
        }

        BattlefieldStateHelper.SaveAux(target, aux);
        await SaveAsync(target, cancellationToken);
        GmOpsAudit.Log(logger, gmWxId, "战场奖励测试", target, $"{kind} {act}");
        return (true, $"✅{Display(target)} 战场奖励测试：{kind} → {act}");
    }

    private BattlefieldRankDef? ResolveBattlefieldRank(string spec)
    {
        spec = spec.Trim();
        if (int.TryParse(spec, out var id))
            return config.BattlefieldRanks.Ranks.FirstOrDefault(r => r.Id == id);
        return config.BattlefieldRanks.Ranks.FirstOrDefault(r =>
            r.Name.Equals(spec, StringComparison.OrdinalIgnoreCase)
            || r.Aliases.Any(a => a.Equals(spec, StringComparison.OrdinalIgnoreCase)));
    }

    private static bool TryParseRealmBranch(string label, out string branch)
    {
        label = label.Trim();
        if (label is "创世祖神" or "creator")
        {
            branch = "creator";
            return true;
        }
        if (label is "灭世祖魔" or "destroyer")
        {
            branch = "destroyer";
            return true;
        }
        branch = "";
        return false;
    }

    private static string Display(PlayerEntity p) => string.IsNullOrWhiteSpace(p.NickName) ? p.WxId : p.NickName!;
}
