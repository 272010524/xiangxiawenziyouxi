using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Conquest;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Conquest;

public sealed class ConquestBeastService(
    XiuxianDbContext db,
    GameConfigStore config) : IConquestBeastService
{
    private ConquestBeastRulesConfigFile Rules => config.ConquestBeastRules;

    public bool IsActive =>
        config.IsConquestTokenActive
        && string.Equals(Rules.Status, "active", StringComparison.OrdinalIgnoreCase)
        && Rules.Pools.Count > 0;

    public async Task<string> ShowHomeAsync(string wxId, CancellationToken cancellationToken = default)
    {
        if (!IsActive) return "❌征伐召唤兽未开放";
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return "❌请先注册角色";
        var beast = ConquestBeastStateHelper.Load(PlayerFlagsHelper.Load(p));
        var conquest = ConquestTokenStateHelper.Load(PlayerFlagsHelper.Load(p));
        var lines = beast.Records.Count == 0
            ? ["（暂无战斗记录）"]
            : beast.Records.Take(5).Select(r =>
                $"{r.AtUtc.ToOffset(TimeSpan.FromHours(8)):MM-dd HH:mm} {(r.Won ? "胜" : "败")} {r.BeastName} {r.RewardSummary}");
        return $"""
            =====征伐召唤兽=====
            📜说明：临时召唤兽，战斗结束即消失，不进宠物背包
            🎫可用雇佣令：{conquest.MercenaryAvailable}
            {(beast.ActiveBattleId is null ? "" : $"⚔进行中：{beast.LastBeastName ?? "召唤兽"}\n")}
            最近记录：
            {string.Join("\n", lines)}
            【使用雇佣令】【征伐召唤】【召唤兽战斗】
            ※自动结算 MVP；征伐令等级影响难度；奖励加成后续接入
            """;
    }

    public async Task<string> ShowBattleStatusAsync(string wxId, CancellationToken cancellationToken = default)
    {
        if (!IsActive) return "❌征伐召唤兽未开放";
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return "❌请先注册角色";
        var beast = ConquestBeastStateHelper.Load(PlayerFlagsHelper.Load(p));
        if (beast.ActiveBattleId is not null)
            return $"⚔召唤兽战斗进行中：{beast.LastBeastName ?? "未知"}（GM 可用完成指令立即结算）";
        if (beast.LastBeastName is null)
            return "（暂无召唤兽战斗；消耗【使用雇佣令】或【征伐召唤】开启自动战斗）";
        return $"上次：{beast.LastBeastName} @ {beast.LastBattleAt}（自动结算已完成，召唤兽已消失）";
    }

    public Task<(bool Ok, string Reply)> BattleViaMercenaryAsync(string wxId, CancellationToken cancellationToken = default) =>
        ResolveAutoBattleAsync(wxId, requireMercenary: true, consumeMercenary: true, ConquestBeastConstants.SourceMercenary, cancellationToken);

    public Task<(bool Ok, string Reply)> BattleViaSummonAsync(string wxId, CancellationToken cancellationToken = default) =>
        ResolveAutoBattleAsync(wxId, requireMercenary: true, consumeMercenary: true, ConquestBeastConstants.SourceSummon, cancellationToken);

    internal async Task<(bool Ok, string Reply)> ResolveAutoBattleAsync(
        string wxId,
        bool requireMercenary,
        bool consumeMercenary,
        string source,
        CancellationToken cancellationToken,
        bool forceWin = false,
        bool gmSkipMercenary = false)
    {
        if (!IsActive) return (false, "❌征伐召唤兽未开放");
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, "❌请先注册角色");
        var flags = PlayerFlagsHelper.Load(p);
        var conquest = ConquestTokenStateHelper.Load(flags);
        ConquestTokenStateHelper.EnsureDailyReset(conquest, DateTimeOffset.UtcNow, config.ConquestTokenRules.ResetHour,
            config.ConquestTokenRules.MercenaryExpiresAtReset);
        var beast = ConquestBeastStateHelper.Load(flags);

        if (beast.ActiveBattleId is not null)
            return (false, "❌召唤兽战斗进行中，请等待结算或联系 GM");

        if (requireMercenary && !gmSkipMercenary && conquest.MercenaryAvailable < 1)
            return (false, "❌无可用雇佣令，请先【雇佣#数量】");

        var beastName = PickBeastName();
        var (playerPower, beastPower) = ConquestBeastPowerCalculator.Calc(p, conquest.TokenLevel, Rules, config);
        var won = forceWin || playerPower >= (long)(beastPower * Rules.Battle.PlayerWinPowerRatio);

        if (consumeMercenary && !gmSkipMercenary)
        {
            conquest.MercenaryAvailable -= 1;
            var lot = conquest.MercenaryTokens.FirstOrDefault(x => !x.Used);
            if (lot is not null) lot.Used = true;
        }

        string rewardSummary = "";
        string? ancestorDropLine = null;
        if (won && Rules.Rewards.WinRequired)
        {
            var reward = RollBeastReward();
            ApplyReward(p, reward);
            rewardSummary = reward.Summary;
            if (ConquestAncestorSetDropService.TryRollOnWin(p, flags, beast, config) is { Dropped: true, DropLine: var drop })
            {
                ancestorDropLine = drop;
                rewardSummary = string.IsNullOrWhiteSpace(rewardSummary)
                    ? drop!
                    : $"{rewardSummary}；{drop}";
            }
        }
        else if (!won)
            rewardSummary = "无奖励";

        ConquestBeastStateHelper.PushRecord(beast, new ConquestBeastRecordEntry
        {
            AtUtc = DateTimeOffset.UtcNow,
            BeastName = beastName,
            Won = won,
            RewardSummary = rewardSummary,
            PlayerPower = playerPower,
            BeastPower = beastPower,
            Source = source
        });
        ConquestTokenStateHelper.PushRecord(conquest, new ConquestRecordEntry
        {
            AtUtc = DateTimeOffset.UtcNow,
            Type = ConquestBeastConstants.RecordMercenaryBattle,
            Count = 1,
            TokensConsumed = 0,
            RewardSummary = $"{beastName} {(won ? "胜" : "败")} {rewardSummary}"
        });
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        var outcome = won ? "胜利" : "失败";
        var extra = won ? $"获得 {rewardSummary}" : "（雇佣令已消耗，无额外惩罚）";
        var tail = ancestorDropLine is null ? "" : $"\n{ancestorDropLine}";
        return (true, $"✅征伐召唤兽·{beastName} 自动结算{outcome}！我方战力 {playerPower:N0} vs 兽 {beastPower:N0}。{extra}{tail}");
    }

    internal async Task<(bool Ok, string Reply)> GmStartPendingAsync(
        string wxId, CancellationToken cancellationToken)
    {
        if (!IsActive) return (false, "❌征伐召唤兽未开放");
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, "❌目标不存在");
        var flags = PlayerFlagsHelper.Load(p);
        var beast = ConquestBeastStateHelper.Load(flags);
        if (beast.ActiveBattleId is not null)
            return (false, "❌已有进行中战斗");
        beast.ActiveBattleId = Guid.NewGuid().ToString("N")[..12];
        beast.LastBeastName = PickBeastName();
        beast.LastBattleAt = DateTimeOffset.UtcNow.ToString("O");
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"✅GM 已开启测试战斗：{beast.LastBeastName}（未消耗雇佣令）");
    }

    internal async Task<(bool Ok, string Reply)> GmCompleteAsync(string wxId, CancellationToken cancellationToken)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, "❌目标不存在");
        var flags = PlayerFlagsHelper.Load(p);
        ConquestBeastStateHelper.Load(flags).ActiveBattleId = null;
        PlayerFlagsHelper.Save(p, flags);
        return await ResolveAutoBattleAsync(wxId, requireMercenary: false, consumeMercenary: false,
            ConquestBeastConstants.SourceGm, cancellationToken, forceWin: true, gmSkipMercenary: true);
    }

    internal async Task<(bool Ok, string Reply)> GmClearAsync(string wxId, CancellationToken cancellationToken)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, "❌目标不存在");
        var flags = PlayerFlagsHelper.Load(p);
        flags.ConquestBeast = new ConquestBeastState();
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, "✅已清空征伐召唤兽状态");
    }

    private string PickBeastName()
    {
        var names = Rules.BeastDisplayNames;
        if (names.Count == 0) return "征伐灵兽";
        return names[Random.Shared.Next(names.Count)];
    }

    private ConquestRewardResult RollBeastReward()
    {
        var poolKey = Rules.Rewards.PoolKey;
        var pool = Rules.Pools.FirstOrDefault(p => p.PoolKey == poolKey) ?? Rules.Pools.FirstOrDefault();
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

    private async Task<PlayerEntity?> RequirePlayerAsync(string wxId, CancellationToken ct) =>
        await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);

    private sealed record ConquestRewardResult(string Summary, List<(string Key, int Count)> Items, long Cultivation);
}
