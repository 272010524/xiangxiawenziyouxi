using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Abstractions.Conquest;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Conquest;

public sealed class ConquestTokenService(
    XiuxianDbContext db,
    GameConfigStore config,
    IConquestBeastService beast,
    IConquestBeastParticipationService participation,
    ILogger<ConquestTokenService> logger) : IConquestTokenService
{
    private ConquestTokenRulesConfigFile Rules => config.ConquestTokenRules;
    private ConquestSweepRewardsConfigFile Rewards => config.ConquestSweepRewards;
    private ConquestTokenLevelingConfigFile Leveling => config.ConquestTokenLeveling;
    private bool LevelingActive => config.IsConquestTokenLevelingActive;

    public bool IsActive =>
        string.Equals(Rules.Status, "active", StringComparison.OrdinalIgnoreCase)
        && string.Equals(Rewards.Status, "active", StringComparison.OrdinalIgnoreCase);

    public async Task<string> ShowHomeAsync(string wxId, CancellationToken cancellationToken = default)
    {
        if (!IsActive) return "❌征伐令玩法未开放";
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return "❌请先注册角色";
        var (flags, conquest) = LoadState(p);
        await PersistDailyResetIfNeededAsync(p, flags, conquest, cancellationToken);
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var tokens = InventoryHelper.Get(inv, Rules.TokenItemKey);
        var unlimited = conquest.GmUnlimitedConquest;
        var remain = ConquestTokenStateHelper.DailyRemaining(conquest, Rules.DailyLimit, unlimited);
        var dailyCap = unlimited ? "无限(GM)" : $"{conquest.DailyUsed}/{Rules.DailyLimit}";
        var levelLine = LevelingActive
            ? ConquestTokenLevelingHelper.FormatProgress(conquest, p.Level, Leveling)
            : "";
        return $"""
            =====⚔征伐令⚔=====
            {levelLine}🎫征伐令：{tokens}
            📅今日已用：{dailyCap}（剩余行动 {remain}）
            📜雇佣令可用：{conquest.MercenaryAvailable}（今日生成 {conquest.MercenaryCreatedToday}）
            💎购买：{Rules.TianjingPrice} 天晶 / 个
            =================
            【购买征伐令#数量】【开启征伐令】【扫荡征伐令#次数】
            【雇佣#数量】【开启雇佣令】【扫荡雇佣令#次数】【征伐记录】
            ※开启=群内参与战；扫荡=秒杀战报（经验按方式 90%/100%）
            """;
    }

    public async Task<string> ShowMercenaryAsync(string wxId, CancellationToken cancellationToken = default)
    {
        if (!IsActive) return "❌征伐令玩法未开放";
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return "❌请先注册角色";
        var (flags, conquest) = LoadState(p);
        await PersistDailyResetIfNeededAsync(p, flags, conquest, cancellationToken);
        var lots = conquest.MercenaryTokens.Where(x => !x.Used).ToList();
        var lines = lots.Count == 0
            ? ["（无待发雇佣令，可用【雇佣#数量】生成）"]
            : lots.Select(l => $"· 来自 {l.FromPlayerId} ×{l.Count} 到期日 {l.ExpiresAt}");
        return $"""
            =====征伐雇佣令=====
            可用次数：{conquest.MercenaryAvailable}
            今日已生成：{conquest.MercenaryCreatedToday}
            {string.Join("\n", lines)}
            【开启雇佣令】【扫荡雇佣令#次数】
            """;
    }

    public async Task<string> ShowRecordsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        if (!IsActive) return "❌征伐令玩法未开放";
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return "❌请先注册角色";
        var (flags, conquest) = LoadState(p);
        await PersistDailyResetIfNeededAsync(p, flags, conquest, cancellationToken);
        if (conquest.Records.Count == 0) return "📜暂无征伐记录";
        var lines = conquest.Records.Take(10).Select(r =>
            $"{r.AtUtc.ToOffset(TimeSpan.FromHours(8)):MM-dd HH:mm} {r.Type}×{r.Count} 耗券{r.TokensConsumed} {r.RewardSummary}");
        return "=====征伐记录=====\n" + string.Join("\n", lines);
    }

    public async Task<(bool Ok, string Reply)> BuyTokensAsync(string wxId, int count, CancellationToken cancellationToken = default)
    {
        if (!IsActive) return (false, "❌征伐令玩法未开放");
        if (count < 1) return (false, "❌数量至少为 1");
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, "❌请先注册角色");
        var cost = (long)Rules.TianjingPrice * count;
        if (p.TianJing < cost) return (false, $"❌天晶不足，需要 {cost:N0}（{Rules.TianjingPrice}/个）");
        p.TianJing -= cost;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        InventoryHelper.Add(inv, Rules.TokenItemKey, count);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"✅购买征伐令×{count}，消耗天晶 {cost:N0}，当前 {InventoryHelper.Get(inv, Rules.TokenItemKey)} 个");
    }

    public async Task<(bool Ok, string Reply)> OpenAsync(string wxId, CancellationToken cancellationToken = default)
    {
        if (!IsActive) return (false, "❌征伐令玩法未开放");
        if (participation.IsActive)
            return (false, "❌请在群内发送【开启征伐令】并 @机器人（需绑定群）");
        return await ExecuteActionsAsync(wxId, 1, Rules.OpenCostToken, ConquestTokenConstants.RecordOpen, consumeDaily: true, cancellationToken);
    }

    public async Task<(bool Ok, string Reply)> OpenInChatAsync(string wxId, string? chatId, CancellationToken cancellationToken = default)
    {
        if (!IsActive) return (false, "❌征伐令玩法未开放");
        if (participation.IsActive)
            return await participation.OpenConquestAsync(wxId, chatId, cancellationToken);
        return await ExecuteActionsAsync(wxId, 1, Rules.OpenCostToken, ConquestTokenConstants.RecordOpen, consumeDaily: true, cancellationToken);
    }

    public async Task<(bool Ok, string Reply)> SweepAsync(string wxId, int count, CancellationToken cancellationToken = default)
    {
        if (!IsActive) return (false, "❌征伐令玩法未开放");
        if (count < 1) return (false, "❌次数至少为 1");
        if (count > Rules.MaxBatchSweep) return (false, $"❌单次最多扫荡 {Rules.MaxBatchSweep} 次");
        if (participation.IsActive)
            return await participation.SweepConquestAsync(wxId, count, cancellationToken);
        return await ExecuteActionsAsync(wxId, count, Rules.SweepCostToken, ConquestTokenConstants.RecordSweep, consumeDaily: true, cancellationToken);
    }

    public async Task<(bool Ok, string Reply)> HireAsync(
        string wxId, int count, string? targetWxId, CancellationToken cancellationToken = default)
    {
        if (!IsActive) return (false, "❌征伐令玩法未开放");
        if (count < 1) return (false, "❌数量至少为 1");
        var issuer = await RequirePlayerAsync(wxId, cancellationToken);
        if (issuer is null) return (false, "❌请先注册角色");

        var target = issuer;
        if (!string.IsNullOrWhiteSpace(targetWxId) && !string.Equals(targetWxId, wxId, StringComparison.OrdinalIgnoreCase))
        {
            var other = await db.Players.FirstOrDefaultAsync(x => x.WxId == targetWxId || x.NickName == targetWxId, cancellationToken);
            if (other is null) return (false, "❌目标玩家不存在（21B 将完善指定雇佣）");
            target = other;
        }

        var (flags, conquest) = LoadState(issuer);
        EnsureReset(conquest);
        var unlimited = conquest.GmUnlimitedConquest;
        var needTokens = Rules.HireCostToken * count;
        var needDaily = Rules.HireConsumesDailyUse ? count : 0;
        var inv = InventoryHelper.Parse(issuer.InventoryJson);
        var haveTokens = InventoryHelper.Get(inv, Rules.TokenItemKey);
        var remain = ConquestTokenStateHelper.DailyRemaining(conquest, Rules.DailyLimit, unlimited);
        if (!unlimited && haveTokens < needTokens)
            return (false, $"❌征伐令不足，需要 {needTokens}，当前 {haveTokens}");
        if (!unlimited && needDaily > 0 && remain < needDaily)
            return (false, $"❌今日行动次数不足，剩余 {remain}/{Rules.DailyLimit}");

        ConquestTokenLevelingResult levelResult = ConquestTokenLevelingResult.None;
        if (!unlimited)
        {
            InventoryHelper.Add(inv, Rules.TokenItemKey, -needTokens);
            InventoryHelper.Save(issuer, inv);
            conquest.DailyUsed += needDaily;
            if (LevelingActive && needDaily > 0)
                levelResult = ConquestTokenLevelingHelper.ApplyActionUses(conquest, issuer.Level, needDaily, Leveling);
        }
        else if (LevelingActive && needDaily > 0)
            levelResult = ConquestTokenLevelingHelper.ApplyActionUses(conquest, issuer.Level, needDaily, Leveling);

        conquest.MercenaryCreatedToday += count;

        if (!ReferenceEquals(issuer, target))
        {
            var targetFlags = PlayerFlagsHelper.Load(target);
            var targetConquest = ConquestTokenStateHelper.Load(targetFlags);
            EnsureReset(targetConquest);
            targetConquest.MercenaryAvailable += count;
            targetConquest.MercenaryReceivedToday += count;
            targetConquest.MercenaryTokens.Add(new ConquestMercenaryLot
            {
                FromPlayerId = wxId,
                Count = count,
                CreatedAt = DateTimeOffset.UtcNow.ToString("O"),
                ExpiresAt = ConquestTokenStateHelper.DailyKey(DateTimeOffset.UtcNow, Rules.ResetHour),
                Used = false
            });
            PlayerFlagsHelper.Save(target, targetFlags);
        }
        else
        {
            conquest.MercenaryAvailable += count;
            conquest.MercenaryReceivedToday += count;
            conquest.MercenaryTokens.Add(new ConquestMercenaryLot
            {
                FromPlayerId = wxId,
                Count = count,
                CreatedAt = DateTimeOffset.UtcNow.ToString("O"),
                ExpiresAt = ConquestTokenStateHelper.DailyKey(DateTimeOffset.UtcNow, Rules.ResetHour),
                Used = false
            });
        }
        PlayerFlagsHelper.Save(issuer, flags);
        issuer.UpdatedAt = DateTimeOffset.UtcNow;
        target.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        var who = target.WxId == wxId ? "自己" : target.NickName ?? target.WxId;
        var suffix = levelResult.LevelUpLine;
        return (true, $"{suffix}✅已向【{who}】生成雇佣令×{count}（当日有效，0点失效）");
    }

    public async Task<(bool Ok, string Reply)> UseMercenaryAsync(string wxId, CancellationToken cancellationToken = default)
    {
        if (!IsActive) return (false, "❌征伐令玩法未开放");
        if (participation.IsActive)
            return (false, "❌请使用【开启雇佣令】参与召唤兽战斗（【使用雇佣令】已停用）");
        if (beast.IsActive)
            return await beast.BattleViaMercenaryAsync(wxId, cancellationToken);
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, "❌请先注册角色");
        var (flags, conquest) = LoadState(p);
        EnsureReset(conquest);
        if (conquest.MercenaryAvailable < 1)
            return (false, "❌无可用雇佣令，请先获得【雇佣#数量】");

        var reward = RollBasicReward();
        ApplyReward(p, reward);
        conquest.MercenaryAvailable -= 1;
        var lot = conquest.MercenaryTokens.FirstOrDefault(x => !x.Used);
        if (lot is not null) lot.Used = true;
        ConquestTokenStateHelper.PushRecord(conquest, new ConquestRecordEntry
        {
            AtUtc = DateTimeOffset.UtcNow,
            Type = ConquestTokenConstants.RecordMercenary,
            Count = 1,
            TokensConsumed = 0,
            RewardSummary = reward.Summary
        });
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"✅使用雇佣令，获得 {reward.Summary}");
    }

    private async Task<(bool Ok, string Reply)> ExecuteActionsAsync(
        string wxId, int actions, int tokensPerAction, string recordType, bool consumeDaily,
        CancellationToken cancellationToken)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, "❌请先注册角色");
        var (flags, conquest) = LoadState(p);
        EnsureReset(conquest);
        var unlimited = conquest.GmUnlimitedConquest;
        var needTokens = tokensPerAction * actions;
        var needDaily = consumeDaily ? actions : 0;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        var haveTokens = InventoryHelper.Get(inv, Rules.TokenItemKey);
        var remain = ConquestTokenStateHelper.DailyRemaining(conquest, Rules.DailyLimit, unlimited);
        if (!unlimited && haveTokens < needTokens)
            return (false, $"❌征伐令不足，需要 {needTokens}，当前 {haveTokens}");
        if (!unlimited && needDaily > 0 && remain < needDaily)
            return (false, $"❌今日行动次数不足，剩余 {remain}/{Rules.DailyLimit}");

        var summaries = new List<string>();
        for (var i = 0; i < actions; i++)
        {
            var reward = RollBasicReward();
            ApplyReward(p, reward);
            summaries.Add(reward.Summary);
        }

        ConquestTokenLevelingResult levelResult = ConquestTokenLevelingResult.None;
        if (!unlimited)
        {
            InventoryHelper.Add(inv, Rules.TokenItemKey, -needTokens);
            InventoryHelper.Save(p, inv);
            if (needDaily > 0) conquest.DailyUsed += needDaily;
            if (LevelingActive && needDaily > 0)
                levelResult = ConquestTokenLevelingHelper.ApplyActionUses(conquest, p.Level, needDaily, Leveling);
        }
        else if (LevelingActive && needDaily > 0)
            levelResult = ConquestTokenLevelingHelper.ApplyActionUses(conquest, p.Level, needDaily, Leveling);

        var merged = SummarizeRewards(summaries);
        ConquestTokenStateHelper.PushRecord(conquest, new ConquestRecordEntry
        {
            AtUtc = DateTimeOffset.UtcNow,
            Type = recordType,
            Count = actions,
            TokensConsumed = unlimited ? 0 : needTokens,
            RewardSummary = merged
        });
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        var verb = recordType == ConquestTokenConstants.RecordSweep ? "扫荡" : "开启";
        return (true, $"{levelResult.LevelUpLine}✅{verb}×{actions} 完成，消耗征伐令 {needTokens}，获得 {merged}（召唤兽战斗后续阶段接入）");
    }

    private void EnsureReset(ConquestTokenState conquest) =>
        ConquestTokenStateHelper.EnsureDailyReset(conquest, DateTimeOffset.UtcNow, Rules.ResetHour, Rules.MercenaryExpiresAtReset);

    private async Task PersistDailyResetIfNeededAsync(
        PlayerEntity p,
        PlayerFlagsState flags,
        ConquestTokenState conquest,
        CancellationToken cancellationToken)
    {
        var keyBefore = conquest.DailyResetKey;
        EnsureReset(conquest);
        if (keyBefore == conquest.DailyResetKey) return;
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
    }

    private (PlayerFlagsState Flags, ConquestTokenState Conquest) LoadState(PlayerEntity p)
    {
        var flags = PlayerFlagsHelper.Load(p);
        return (flags, ConquestTokenStateHelper.Load(flags));
    }

    private async Task<PlayerEntity?> RequirePlayerAsync(string wxId, CancellationToken ct) =>
        await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);

    private ConquestRewardResult RollBasicReward()
    {
        var pool = Rewards.Pools.FirstOrDefault(p => p.PoolKey == Rules.BaseRewardPoolKey)
                   ?? Rewards.Pools.FirstOrDefault();
        if (pool is null || pool.Entries.Count == 0)
            return new ConquestRewardResult("（无奖励配置）", [], 0);

        var totalWeight = pool.Entries.Sum(e => e.Weight);
        var roll = Random.Shared.Next(totalWeight);
        var acc = 0;
        ConquestRewardEntryDef? pick = null;
        foreach (var e in pool.Entries)
        {
            acc += e.Weight;
            if (roll < acc) { pick = e; break; }
        }
        pick ??= pool.Entries[^1];
        var count = pick.MinCount >= pick.MaxCount
            ? pick.MinCount
            : Random.Shared.Next(pick.MinCount, pick.MaxCount + 1);
        var parts = new List<string> { $"{config.GetItemName(pick.ItemKey)}×{count}" };
        long cult = 0;
        if (pool.Cultivation is { Max: > 0 } c)
        {
            cult = c.Min >= c.Max ? c.Min : Random.Shared.NextInt64(c.Min, c.Max + 1);
            parts.Add($"修为+{cult:N0}");
        }
        return new ConquestRewardResult(string.Join("、", parts), [(pick.ItemKey, count)], cult);
    }

    private static void ApplyReward(PlayerEntity p, ConquestRewardResult reward)
    {
        var inv = InventoryHelper.Parse(p.InventoryJson);
        foreach (var (key, count) in reward.Items)
            InventoryHelper.Add(inv, key, count);
        InventoryHelper.Save(p, inv);
        if (reward.Cultivation > 0)
            p.Cultivation += reward.Cultivation;
    }

    private static string SummarizeRewards(List<string> summaries) =>
        summaries.Count <= 3 ? string.Join("；", summaries) : $"{summaries[0]} 等×{summaries.Count}";

    private sealed record ConquestRewardResult(string Summary, List<(string Key, int Count)> Items, long Cultivation);
}
