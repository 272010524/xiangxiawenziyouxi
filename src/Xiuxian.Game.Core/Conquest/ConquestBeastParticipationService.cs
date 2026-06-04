using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Conquest;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.SpiritualRoot;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Conquest;

public sealed class ConquestBeastParticipationService(
    XiuxianDbContext db,
    GameConfigStore config,
    ConquestBeastParticipationStore store) : IConquestBeastParticipationService
{
    private ConquestBeastParticipationRulesConfigFile Rules => config.ConquestBeastParticipation;
    private ConquestBeastRulesConfigFile BeastRules => config.ConquestBeastRules;

    public bool IsActive =>
        config.IsConquestTokenActive
        && string.Equals(Rules.Status, "active", StringComparison.OrdinalIgnoreCase)
        && Rules.Battle.ReplacesAutoResolveMvp;

    public Task<bool> IsInBattleAsync(string wxId, CancellationToken ct = default) =>
        Task.FromResult(store.FindActiveByWxId(wxId) is not null);

    public Task<bool> HasActiveBattleInChatAsync(string? chatId, CancellationToken ct = default) =>
        Task.FromResult(store.GetActiveByChatId(chatId) is not null);

    public bool LooksLikeCombatInput(string text)
    {
        text = text.Trim();
        if (text.Equals("A", StringComparison.OrdinalIgnoreCase)
            || text.Equals("a", StringComparison.OrdinalIgnoreCase)
            || text.Equals("普攻", StringComparison.OrdinalIgnoreCase)
            || text.Equals("复活", StringComparison.OrdinalIgnoreCase))
            return true;
        return text.Length is > 0 and <= 16 && !text.StartsWith('【');
    }

    public Task<(bool Ok, string Reply)> OpenMercenaryAsync(string wxId, string? chatId, CancellationToken ct = default) =>
        OpenAsync(wxId, chatId, ConquestBeastExpMode.OpenMercenary, consumeMercenary: true, consumeConquestToken: false, consumeDaily: false, ct);

    public Task<(bool Ok, string Reply)> OpenConquestAsync(string wxId, string? chatId, CancellationToken ct = default) =>
        OpenAsync(wxId, chatId, ConquestBeastExpMode.OpenConquestToken, consumeMercenary: false, consumeConquestToken: true, consumeDaily: true, ct);

    public Task<(bool Ok, string Reply)> SweepMercenaryAsync(string wxId, int count, CancellationToken ct = default) =>
        SweepInstantAsync(wxId, count, ConquestBeastExpMode.SweepMercenary, useMercenary: true, ct);

    public Task<(bool Ok, string Reply)> SweepConquestAsync(string wxId, int count, CancellationToken ct = default) =>
        SweepInstantAsync(wxId, count, ConquestBeastExpMode.SweepConquestToken, useMercenary: false, ct);

    public async Task<(bool Handled, string? Reply)> TryHandleCombatInputAsync(
        string wxId, string? chatId, string input, CancellationToken ct = default)
    {
        if (!IsActive) return (false, null);
        var session = store.GetActiveByChatId(chatId);
        if (session is null) return (false, null);

        input = input.Trim();
        if (input.Equals("复活", StringComparison.OrdinalIgnoreCase))
            return (true, await ReviveAsync(session, wxId, ct));

        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (true, "❌请先注册角色");

        if (DateTimeOffset.UtcNow >= session.EndsAt)
            return (true, await SettleAsync(session, ct));

        var part = await EnsureParticipantAsync(session, p, ct);
        if (part.Dead)
            return (true, "☠你已阵亡，发送【复活】等待30秒后可再战");

        var skill = CombatSkillResolver.Resolve(p, input, config);
        var stats = AttributeCalculator.CalcCombatStats(p, config);
        var spiritualCtx = BuildSpiritualContext(p, config);
        var profile = CombatEngagementProfile.For(CombatMode.Boss);
        var turn = CombatTurnResolver.Resolve(
            stats.Atk, session.BeastDefense, skill, profile, config, spiritualCtx);
        var dmg = Math.Max(1, turn.DamageDealt - session.BeastDefense / 10);
        session.BeastHp = Math.Max(0, session.BeastHp - dmg);
        part.DamageDealt += dmg;

        if (session.BeastHp <= 0)
            return (true, await SettleAsync(session, ct));

        var remain = (int)(session.EndsAt - DateTimeOffset.UtcNow).TotalSeconds;
        var action = skill?.Name ?? "普通攻击";
        return (true, $"""
            【{part.Nick}】对【{session.BeastName}】{action}造成🗡{dmg}
            兽血 🩸{session.BeastHp}/{session.BeastMaxHp} · 你的伤害累计 {part.DamageDealt:N0}
            剩余 {remain} 秒 · @我 A/技能名 继续 · 【复活】阵亡可用
            """);
    }

    private async Task<(bool Ok, string Reply)> OpenAsync(
        string wxId,
        string? chatId,
        ConquestBeastExpMode mode,
        bool consumeMercenary,
        bool consumeConquestToken,
        bool consumeDaily,
        CancellationToken ct)
    {
        if (!IsActive) return (false, "❌召唤兽参与战未开放");
        if (string.IsNullOrWhiteSpace(chatId))
            return (false, "❌请在微信群内 @机器人 发送开启指令");
        var p = await RequirePlayerAsync(wxId, ct);
        if (p is null) return (false, "❌请先注册角色");

        if (store.GetActiveByChatId(chatId) is not null)
            return (false, "❌本群已有进行中的召唤兽，请等待结算");

        var flags = PlayerFlagsHelper.Load(p);
        var conquest = ConquestTokenStateHelper.Load(flags);
        var beast = ConquestBeastStateHelper.Load(flags);
        ConquestTokenStateHelper.EnsureDailyReset(conquest, DateTimeOffset.UtcNow,
            config.ConquestTokenRules.ResetHour, config.ConquestTokenRules.MercenaryExpiresAtReset);

        if (beast.ActiveBattleId is not null)
            return (false, "❌你已有进行中的召唤兽");

        var tokenRules = config.ConquestTokenRules;
        var unlimited = conquest.GmUnlimitedConquest;
        if (consumeMercenary && conquest.MercenaryAvailable < 1)
            return (false, "❌无可用雇佣令");
        if (consumeConquestToken)
        {
            var inv = InventoryHelper.Parse(p.InventoryJson);
            if (!unlimited && InventoryHelper.Get(inv, tokenRules.TokenItemKey) < tokenRules.OpenCostToken)
                return (false, "❌征伐令不足");
            if (!unlimited && ConquestTokenStateHelper.DailyRemaining(conquest, tokenRules.DailyLimit, false) < 1)
                return (false, $"❌今日行动次数不足（上限 {tokenRules.DailyLimit}）");
        }

        var (hp, atk, def) = ConquestBeastStatScaler.Scale(p.Level, Rules.BeastScaling);
        var battleId = Guid.NewGuid().ToString("N")[..12];
        var now = DateTimeOffset.UtcNow;
        var session = new ConquestBeastParticipationSession
        {
            BattleId = battleId,
            HostWxId = wxId,
            ChatId = chatId,
            HostNick = p.NickName ?? wxId,
            BeastName = PickBeastName(),
            BeastLevel = p.Level,
            BeastMaxHp = hp,
            BeastHp = hp,
            BeastAttack = atk,
            BeastDefense = def,
            StartedAt = now,
            EndsAt = now.AddSeconds(Rules.Battle.DurationSeconds),
            ExpMode = mode
        };
        if (!store.TryAdd(session))
            return (false, "❌开启失败，请重试");

        if (consumeMercenary)
        {
            conquest.MercenaryAvailable -= 1;
            var lot = conquest.MercenaryTokens.FirstOrDefault(x => !x.Used);
            if (lot is not null) lot.Used = true;
        }

        if (consumeConquestToken && !unlimited)
        {
            var inv = InventoryHelper.Parse(p.InventoryJson);
            InventoryHelper.Add(inv, tokenRules.TokenItemKey, -tokenRules.OpenCostToken);
            InventoryHelper.Save(p, inv);
            if (consumeDaily) conquest.DailyUsed += 1;
        }

        beast.ActiveBattleId = battleId;
        beast.LastBeastName = session.BeastName;
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        var costLine = consumeMercenary
            ? $"消耗雇佣令:1\n剩余雇佣令:{conquest.MercenaryAvailable}"
            : $"消耗征伐令:{tokenRules.OpenCostToken}";
        return (true, $"""
            @{session.HostNick} 使用{(consumeMercenary ? "雇佣令" : "征伐令")},召唤阵法开启
            {costLine}
            =====================
            召唤兽👹【{session.BeastName}】携带大量天材地宝,击杀有几率掉落,参与者均有机会获得!
            等级:{session.BeastLevel}级
            生命:{session.BeastMaxHp:N0}
            攻击:{session.BeastAttack:N0}
            防御:{session.BeastDefense:N0}
            =====================
            @我 A/技能 开始参与（5分钟内）
            """);
    }

    private async Task<(bool Ok, string Reply)> SweepInstantAsync(
        string wxId, int count, ConquestBeastExpMode mode, bool useMercenary, CancellationToken ct)
    {
        if (!IsActive) return (false, "❌召唤兽扫荡未开放");
        if (count < 1) return (false, "❌次数至少为 1");
        var tokenRules = config.ConquestTokenRules;
        if (count > tokenRules.MaxBatchSweep) return (false, $"❌单次最多 {tokenRules.MaxBatchSweep} 次");

        var p = await RequirePlayerAsync(wxId, ct);
        if (p is null) return (false, "❌请先注册角色");
        var flags = PlayerFlagsHelper.Load(p);
        var conquest = ConquestTokenStateHelper.Load(flags);
        EnsureReset(conquest);

        var unlimited = conquest.GmUnlimitedConquest;
        if (useMercenary)
        {
            if (conquest.MercenaryAvailable < count)
                return (false, $"❌雇佣令不足，需要 {count}，剩余 {conquest.MercenaryAvailable}");
        }
        else
        {
            var inv = InventoryHelper.Parse(p.InventoryJson);
            var need = tokenRules.SweepCostToken * count;
            if (!unlimited && InventoryHelper.Get(inv, tokenRules.TokenItemKey) < need)
                return (false, $"❌征伐令不足，需要 {need}");
            if (!unlimited && ConquestTokenStateHelper.DailyRemaining(conquest, tokenRules.DailyLimit, false) < count)
                return (false, $"❌今日行动不足，剩余 {ConquestTokenStateHelper.DailyRemaining(conquest, tokenRules.DailyLimit, false)}");
        }

        var rate = ExpRate(mode);
        var basePool = (long)(config.GetExpToNext(p.Level) * Rules.Experience.FractionOfLevelExp);
        var totalCult = (long)(basePool * rate * count);
        p.Cultivation += totalCult;

        if (useMercenary)
        {
            conquest.MercenaryAvailable -= count;
            for (var i = 0; i < count && conquest.MercenaryTokens.Any(x => !x.Used); i++)
            {
                var lot = conquest.MercenaryTokens.First(x => !x.Used);
                lot.Used = true;
            }
        }
        else if (!unlimited)
        {
            var inv = InventoryHelper.Parse(p.InventoryJson);
            InventoryHelper.Add(inv, tokenRules.TokenItemKey, -tokenRules.SweepCostToken * count);
            InventoryHelper.Save(p, inv);
            conquest.DailyUsed += count;
        }

        var itemLines = new List<string>();
        for (var i = 0; i < count; i++)
            itemLines.AddRange(RollPlaceholderItems(p));

        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        var beastName = PickBeastName();
        var pct = (int)(rate * 100);
        return (true, $"""
            {p.NickName ?? wxId}凌厉攻击爆发，召唤兽【{beastName}】尚未站稳便被击溃×{count}。
            【秒杀】修为:{totalCult:N0}（{pct}%经验池×{count}）
            =====================
            掉落物品（占位池·概率表待客户）
            {string.Join("\n", itemLines.Distinct())}
            """);
    }

    private async Task<string> SettleAsync(ConquestBeastParticipationSession session, CancellationToken ct)
    {
        if (session.Settled) return "战斗已结算";
        session.Settled = true;
        var totalDamage = session.Participants.Values.Sum(x => x.DamageDealt);
        if (totalDamage <= 0) totalDamage = 1;

        var basePool = (long)(config.GetExpToNext(session.BeastLevel) * Rules.Experience.FractionOfLevelExp);
        var rate = ExpRate(session.ExpMode);
        var pool = (long)(basePool * rate);

        var host = await db.Players.FirstOrDefaultAsync(x => x.WxId == session.HostWxId, ct);
        var rankLines = new List<string>();
        var idx = 1;
        foreach (var part in session.Participants.Values.OrderByDescending(x => x.DamageDealt))
        {
            var share = part.DamageDealt / (double)totalDamage;
            var cult = (long)(pool * share);
            part.CultivationAwarded = cult;
            var player = await db.Players.FirstOrDefaultAsync(x => x.WxId == part.WxId, ct);
            if (player is not null)
            {
                player.Cultivation += cult;
                player.UpdatedAt = DateTimeOffset.UtcNow;
            }
            rankLines.Add($"{idx}.{part.Nick}\n伤害:{part.DamageDealt:N0} 修为:{cult:N0}");
            idx++;
        }

        var dropLines = await AssignRandomDropsAsync(session, ct);
        if (host is not null)
        {
            var flags = PlayerFlagsHelper.Load(host);
            var beast = ConquestBeastStateHelper.Load(flags);
            beast.ActiveBattleId = null;
            ConquestBeastStateHelper.PushRecord(beast, new ConquestBeastRecordEntry
            {
                AtUtc = DateTimeOffset.UtcNow,
                BeastName = session.BeastName,
                Won = true,
                RewardSummary = $"参与{session.Participants.Count}人",
                Source = session.ExpMode.ToString()
            });
            if (ConquestAncestorSetDropService.TryRollOnWin(host, flags, beast, config) is { Dropped: true, DropLine: var anc })
                dropLines.Add(anc!);
            PlayerFlagsHelper.Save(host, flags);
        }

        await db.SaveChangesAsync(ct);
        store.Remove(session);

        return $"""
            ===={session.BeastName}之战成绩====
            {string.Join("\n", rankLines)}
            ===================
            掉落物品
            {(dropLines.Count == 0 ? "（掉落表待客户，暂无物品）" : string.Join("\n", dropLines))}
            """;
    }

    private async Task<string> ReviveAsync(ConquestBeastParticipationSession session, string wxId, CancellationToken ct)
    {
        if (!session.Participants.TryGetValue(wxId, out var part) || !part.Dead)
            return "无需复活";
        var cd = Rules.Battle.ReviveCooldownSeconds;
        if (part.LastReviveAt is { } last && (DateTimeOffset.UtcNow - last).TotalSeconds < cd)
            return $"⏳复活冷却，请{(int)(cd - (DateTimeOffset.UtcNow - last).TotalSeconds)}秒后再试";
        part.Dead = false;
        part.Hp = part.MaxHp;
        part.LastReviveAt = DateTimeOffset.UtcNow;
        return $"✅{part.Nick} 已复活，可继续 @我 A/技能";
    }

    private async Task<ConquestBeastParticipant> EnsureParticipantAsync(
        ConquestBeastParticipationSession session, PlayerEntity p, CancellationToken ct)
    {
        if (session.Participants.TryGetValue(p.WxId, out var existing)) return existing;
        var stats = AttributeCalculator.CalcCombatStats(p, config);
        var part = new ConquestBeastParticipant
        {
            WxId = p.WxId,
            Nick = p.NickName ?? p.WxId,
            MaxHp = stats.Hp,
            Hp = stats.Hp
        };
        session.Participants[p.WxId] = part;
        await Task.CompletedTask;
        return part;
    }

    private async Task<List<string>> AssignRandomDropsAsync(
        ConquestBeastParticipationSession session, CancellationToken ct)
    {
        if (!Rules.Items.UsePlaceholderPoolFromBeastRules || BeastRules.Pools.Count == 0)
            return [];
        var attackers = session.Participants.Values.Where(x => x.DamageDealt > 0).ToList();
        if (attackers.Count == 0) attackers = [.. session.Participants.Values];
        if (attackers.Count == 0) return [];

        var lines = new List<string>();
        var pool = BeastRules.Pools.FirstOrDefault(p => p.PoolKey == BeastRules.Rewards.PoolKey)
                   ?? BeastRules.Pools[0];
        foreach (var entry in pool.Entries.Take(4))
        {
            var winner = attackers[Random.Shared.Next(attackers.Count)];
            var count = entry.MinCount >= entry.MaxCount
                ? entry.MinCount
                : Random.Shared.Next(entry.MinCount, entry.MaxCount + 1);
            var player = await db.Players.FirstOrDefaultAsync(x => x.WxId == winner.WxId, ct);
            if (player is not null)
            {
                var inv = InventoryHelper.Parse(player.InventoryJson);
                InventoryHelper.Add(inv, entry.ItemKey, count);
                InventoryHelper.Save(player, inv);
                player.UpdatedAt = DateTimeOffset.UtcNow;
            }
            lines.Add($"【{config.GetItemName(entry.ItemKey)}×{count}】被{winner.Nick}捡取");
        }
        return lines;
    }

    private List<string> RollPlaceholderItems(PlayerEntity p)
    {
        var lines = new List<string>();
        if (BeastRules.Pools.Count == 0) return lines;
        var pool = BeastRules.Pools[0];
        var inv = InventoryHelper.Parse(p.InventoryJson);
        foreach (var entry in pool.Entries)
        {
            var count = entry.MinCount >= entry.MaxCount
                ? entry.MinCount
                : Random.Shared.Next(entry.MinCount, entry.MaxCount + 1);
            InventoryHelper.Add(inv, entry.ItemKey, count);
            lines.Add($"【{config.GetItemName(entry.ItemKey)}】×{count}");
        }
        InventoryHelper.Save(p, inv);
        return lines;
    }

    private double ExpRate(ConquestBeastExpMode mode) => mode switch
    {
        ConquestBeastExpMode.OpenConquestToken => Rules.Experience.Rates.OpenConquestToken,
        ConquestBeastExpMode.SweepConquestToken => Rules.Experience.Rates.SweepConquestToken,
        ConquestBeastExpMode.OpenMercenary => Rules.Experience.Rates.OpenMercenary,
        ConquestBeastExpMode.SweepMercenary => Rules.Experience.Rates.SweepMercenary,
        _ => 1.0
    };

    private static SpiritualCombatContext? BuildSpiritualContext(PlayerEntity p, GameConfigStore config)
    {
        if (!config.IsSpiritualRootGameplayActive) return null;
        return new SpiritualCombatContext(
            SpiritualCombatRootIds.Resolve(p),
            DefenderRootId: null,
            DomainDamageMultiplier: 1.0);
    }

    private string PickBeastName()
    {
        var names = Rules.BeastDisplayNames;
        if (names.Count == 0) names = BeastRules.BeastDisplayNames;
        return names.Count == 0 ? "征伐灵兽" : names[Random.Shared.Next(names.Count)];
    }

    private void EnsureReset(ConquestTokenState conquest) =>
        ConquestTokenStateHelper.EnsureDailyReset(conquest, DateTimeOffset.UtcNow,
            config.ConquestTokenRules.ResetHour, config.ConquestTokenRules.MercenaryExpiresAtReset);

    private async Task<PlayerEntity?> RequirePlayerAsync(string wxId, CancellationToken ct) =>
        await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
}
