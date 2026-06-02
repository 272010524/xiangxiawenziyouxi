using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Battlefield;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Battlefield;

public sealed class BattlefieldService(XiuxianDbContext db, GameConfigStore config) : IBattlefieldService
{
    private const string MeritInsufficient = "❌战功积分不足，无法兑换";
    private const int KunlunRepCap = 80000;
    private const int MaxRecords = 20;

    public async Task<string> ShowBattlefieldAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return BattlefieldTexts.NeedRegister;
        var rank = GetRank(p.BattlefieldRankId);
        var rankLine = FormatRankLine(p, rank);
        var aux = BattlefieldStateHelper.LoadAux(p);
        BattlefieldStateHelper.EnsureWeeklyEntries(aux, DateTimeOffset.UtcNow, config.BattlefieldRules.WeeklyMatchLimit);
        var weeklyLimit = config.BattlefieldRules.WeeklyMatchLimit;
        var remain = BattlefieldStateHelper.WeeklyRemaining(aux, weeklyLimit);
        var status = BattlefieldStateHelper.IsMatchActive(aux) ? "已匹配/组队" : "空闲";
        return $"""
            =====⚔征伐战场⚔=====
            {rankLine}
            🎖赛季战功：{p.SeasonBattlefieldMerit}
            🏛战功阁可用：{p.BattlefieldMerit}
            📅本周剩余：{remain}/{weeklyLimit}
            状态：{status}
            单场8分钟 · 击杀+3战功 · 胜方30击杀结束
            =================
            【匹配战场】【取消匹配战场】【创建战场队伍】【战场队伍】
            【我方战场】【敌方战场】【战前数据】
            【战场规则】【战场指令】【战场记录】
            【领取战场周奖励】【领取战场赛季奖励】【领取战场补偿】
            【战功阁】【战功兑换#编号】
            【消除挂机惩罚】
            【移动战场】【复活】战斗中：A / 技能名 / A#编号 / 技能名#编号
            """;
    }

    public Task<string> ShowRulesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult("""
            =====战场规则=====
            · 实时复活击杀制，取消三局二胜
            · 单场8分钟，胜方累计30击杀结束
            · 每击败1人+3战功；失败不扣战功，仅挂机扣战功
            · 赛季战功展示；战功阁战功可消费并跨赛季保留
            · 累计胜方MVP第3次：结算额外+1星
            · 累计败方MVP第3次：结算免除扣星
            · 顶级MVP：胜方输出≥全队70%额外加星（败方无）
            · 1挑3已废弃
            """);

    public Task<string> ShowCommandsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult("""
            =====战场指令=====
            【战场】【战场规则】【战场指令】【战场记录】
            【领取战场周奖励】【领取战场赛季奖励】【领取战场补偿】
            【匹配战场】【取消匹配战场】【创建战场队伍】【同意战场】
            【战场队伍】【我方战场】【敌方战场】【战前数据】
            【战功阁】【战功兑换#编号】【消除挂机惩罚】
            【移动战场】【复活】
            平A：A / A#编号 / BOSS#A / @机器人A
            技能：技能名 / 技能名#编号 / BOSS#技能名 / @机器人技能名
            """);

    public async Task<string> ShowRecordsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return BattlefieldTexts.NeedRegister;
        var aux = BattlefieldStateHelper.LoadAux(p);
        if (aux.Records.Count == 0)
            return "暂无战场记录，参与对局后将在此展示。";
        var lines = aux.Records.OrderByDescending(r => r.At).Take(10)
            .Select(r => $"{r.At.LocalDateTime:MM-dd HH:mm} {r.Summary}");
        return "=====战场记录=====\n" + string.Join("\n", lines);
    }

    public async Task<(bool Ok, string Reply)> ClaimWeeklyRewardAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, BattlefieldTexts.NeedRegister);
        var rank = GetRank(p.BattlefieldRankId);
        if (rank is null || !rank.WeeklyRewardEligible)
            return (false, "当前段位无可领取周奖励");
        if (!config.BattlefieldRewards.RewardsByRankId.TryGetValue(p.BattlefieldRankId.ToString(), out var entry) ||
            entry.Weekly is null)
            return (false, "当前段位无可领取周奖励");
        var aux = BattlefieldStateHelper.LoadAux(p);
        var week = BattlefieldStateHelper.IsoWeekKey();
        if (!aux.GmUnlimitedWeeklyReward &&
            string.Equals(aux.WeeklyClaimIsoWeek, week, StringComparison.Ordinal))
            return (false, "❌本周已领取战场周奖励");
        aux.WeeklyClaimIsoWeek = week;
        GrantRewardBundle(p, entry.Weekly.KunlunReputation, entry.Weekly.BattlefieldMerit, entry.Weekly.ContractAdvanceStone);
        BattlefieldStateHelper.SaveAux(p, aux);
        await SaveAsync(p, cancellationToken);
        return (true, $"🎁周奖励已领取（{rank.Name}）\n{FormatBundle(entry.Weekly)}");
    }

    public async Task<(bool Ok, string Reply)> ClaimSeasonRewardAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, BattlefieldTexts.NeedRegister);
        if (p.BattlefieldRankId < config.BattlefieldRewards.SeasonClaimMinRankId ||
            (p.BattlefieldRankId == config.BattlefieldRewards.SeasonClaimMinRankId &&
             p.BattlefieldStars < config.BattlefieldRewards.SeasonClaimMinStars))
            return (false, "上赛季段位未达征伐精英⭐⭐，无法领取赛季奖励");
        var rank = GetRank(p.BattlefieldRankId);
        if (rank is null || !rank.SeasonRewardEligible)
            return (false, "当前段位无可领取赛季奖励");
        if (!config.BattlefieldRewards.RewardsByRankId.TryGetValue(p.BattlefieldRankId.ToString(), out var entry) ||
            entry.Season is null)
            return (false, "当前段位无可领取赛季奖励");
        var aux = BattlefieldStateHelper.LoadAux(p);
        var seasonKey = "S-current";
        if (!aux.GmUnlimitedSeasonReward &&
            string.Equals(aux.SeasonClaimSeasonKey, seasonKey, StringComparison.Ordinal))
            return (false, "❌本赛季赛季奖励已领取");
        aux.SeasonClaimSeasonKey = seasonKey;
        var s = entry.Season;
        GrantRewardBundle(p, s.KunlunReputation, s.BattlefieldMerit, s.ContractAdvanceStone);
        ApplyRankInherit(p, s.InheritRankId, s.InheritStage, s.InheritStars);
        aux.WinMvpCount = aux.LoseMvpCount = 0;
        BattlefieldStateHelper.SaveAux(p, aux);
        await SaveAsync(p, cancellationToken);
        var inheritRank = GetRank(s.InheritRankId);
        return (true, $"🎁赛季奖励已领取\n{FormatBundle(s)}\n继承→{inheritRank?.Name} {s.InheritStage}阶{s.InheritStars}星");
    }

    public async Task<(bool Ok, string Reply)> ClaimCompensationAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, BattlefieldTexts.NeedRegister);
        var aux = BattlefieldStateHelper.LoadAux(p);
        var need = config.BattlefieldRules.CompensationWinOrLoseStreak;
        if (aux.WinStreak < need && aux.LoseStreak < need)
            return (false, $"需{need}连胜或{need}连败才可领取补偿");
        var today = BattlefieldStateHelper.TodayKey();
        if (string.Equals(aux.CompensationClaimDate, today, StringComparison.Ordinal))
            return (false, "❌今日已领取战场补偿");
        aux.CompensationClaimDate = today;
        aux.WinStreak = 0;
        aux.LoseStreak = 0;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        InventoryHelper.Add(inv, config.BattlefieldRules.CompensationItemKey, config.BattlefieldRules.CompensationItemCount);
        InventoryHelper.Save(p, inv);
        BattlefieldStateHelper.SaveAux(p, aux);
        await SaveAsync(p, cancellationToken);
        return (true, $"🎁补偿：{config.GetItemName(config.BattlefieldRules.CompensationItemKey)}×{config.BattlefieldRules.CompensationItemCount}");
    }

    public async Task<string> ShowMeritShopAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return BattlefieldTexts.NeedRegister;
        var lines = config.BattlefieldShop.Entries.Select(e =>
        {
            var gate = e.MinRankId > 0 ? $" 需{GetRank(e.MinRankId)?.Name}" : "";
            return $"{e.Id}.{e.Name} 战功{e.CostMerit}{gate}";
        });
        return $"""
            =====战功阁=====
            可用战功：{p.BattlefieldMerit}
            {string.Join("\n", lines)}
            【战功兑换#编号】
            """;
    }

    public async Task<(bool Ok, string Reply)> ExchangeMeritAsync(string wxId, int entryId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, BattlefieldTexts.NeedRegister);
        var entry = config.BattlefieldShop.Entries.FirstOrDefault(x => x.Id == entryId);
        if (entry is null) return (false, BattlefieldTexts.CmdError);
        if (entry.MinRankId > 0 && p.BattlefieldRankId < entry.MinRankId)
            return (false, entry.FailMessage ?? "段位不足，无法兑换");
        if (p.BattlefieldMerit < entry.CostMerit)
            return (false, MeritInsufficient);
        p.BattlefieldMerit -= entry.CostMerit;
        var rewardLine = ApplyShopReward(p, entry);
        await SaveAsync(p, cancellationToken);
        return (true, $"🎁兑换【{entry.Name}】\n{rewardLine}\n剩余战功：{p.BattlefieldMerit}");
    }

    public async Task<(bool Ok, string Reply)> ClearAfkPenaltyAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, BattlefieldTexts.NeedRegister);
        var aux = BattlefieldStateHelper.LoadAux(p);
        if (aux.BannedUntil is null || aux.BannedUntil <= DateTimeOffset.UtcNow)
            return (false, "❌当前没有挂机惩罚");
        var cost = config.BattlefieldRules.AfkUnbanCrystalCost;
        if (p.BoundTianJing < cost)
            return (false, $"需要绑定天晶×{cost}");
        p.BoundTianJing -= cost;
        aux.BannedUntil = null;
        BattlefieldStateHelper.SaveAux(p, aux);
        await SaveAsync(p, cancellationToken);
        return (true, "✅已解除挂机禁赛（消耗绑定天晶）");
    }

    internal void ApplyRankInherit(PlayerEntity p, int inheritRankId, int inheritStage, int inheritStars)
    {
        p.BattlefieldRankId = inheritRankId;
        p.BattlefieldStage = inheritStage;
        p.BattlefieldStars = Math.Max(1, inheritStars);
    }

    internal void GrantRewardBundle(PlayerEntity p, int kunlunRep, int merit, int contractStones)
    {
        if (kunlunRep > 0)
            p.KunlunReputation = Math.Min(KunlunRepCap, p.KunlunReputation + kunlunRep);
        if (merit > 0)
        {
            p.BattlefieldMerit += merit;
            p.SeasonBattlefieldMerit += merit;
        }
        if (contractStones > 0)
        {
            var inv = InventoryHelper.Parse(p.InventoryJson);
            InventoryHelper.Add(inv, "contract_advance_stone", contractStones);
            InventoryHelper.Save(p, inv);
        }
    }

    private string ApplyShopReward(PlayerEntity p, BattlefieldShopEntryDef entry)
    {
        switch (entry.RewardType.ToLowerInvariant())
        {
            case "kunluncontribution":
                p.KunlunFeathers += entry.RewardAmount;
                return $"昆仑贡献+{entry.RewardAmount}";
            case "spiritcrystal":
                p.SpiritCrystals += entry.RewardAmount;
                return $"灵晶+{entry.RewardAmount}";
            case "randompet":
            case "randomgeneral":
                var pool = entry.RewardPoolTag ?? "";
                if (!config.BattlefieldRandomPools.Pools.TryGetValue(pool, out var keys) || keys.Count == 0)
                    return "奖励池未配置";
                var key = keys[Random.Shared.Next(keys.Count)];
                var inv = InventoryHelper.Parse(p.InventoryJson);
                InventoryHelper.Add(inv, key, 1);
                InventoryHelper.Save(p, inv);
                return $"{config.GetItemName(key)}×1";
            default:
                return "未知奖励类型";
        }
    }

    private static string FormatRankLine(PlayerEntity p, BattlefieldRankDef? rank)
    {
        var name = rank?.Name ?? "征伐新兵";
        if (rank?.StarsFrozen == true)
            return $"段位：{name}（顶段·星{ p.BattlefieldStars}）";
        if (rank?.UseStage == true)
            return $"段位：{name} {p.BattlefieldStage}阶{p.BattlefieldStars}星";
        return $"段位：{name} {p.BattlefieldStars}星";
    }

    private static string FormatBundle(BattlefieldRewardBundle b)
    {
        var parts = new List<string>();
        if (b.KunlunReputation > 0) parts.Add($"声望+{b.KunlunReputation}");
        if (b.BattlefieldMerit > 0) parts.Add($"战功+{b.BattlefieldMerit}");
        if (b.ContractAdvanceStone > 0) parts.Add($"契约进阶石×{b.ContractAdvanceStone}");
        return string.Join(" ", parts);
    }

    private BattlefieldRankDef? GetRank(int id) =>
        config.BattlefieldRanks.Ranks.FirstOrDefault(r => r.Id == id);

    private async Task<PlayerEntity?> RequirePlayerAsync(string wxId, CancellationToken ct)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return null;
        BattlefieldStateHelper.EnsureDefaults(p);
        return p;
    }

    private async Task SaveAsync(PlayerEntity p, CancellationToken ct)
    {
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }
}

internal static class BattlefieldTexts
{
    public const string NeedRegister = "请先【注册】";
    public const string CmdError = "❌指令错误";
}
