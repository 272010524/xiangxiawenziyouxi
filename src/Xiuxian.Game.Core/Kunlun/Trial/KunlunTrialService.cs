using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Abstractions.Kunlun;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Kunlun.Trial;

public sealed class KunlunTrialService(
    XiuxianDbContext db,
    GameConfigStore config,
    KunlunTrialMatchStore matchStore,
    KunlunTrialCombatStore combatStore,
    IServiceScopeFactory scopeFactory,
    ILogger<KunlunTrialService> logger) : IKunlunTrialService
{
    private KunlunTrialRulesConfigFile Rules => config.KunlunTrialRules;
    private KunlunTrialRanksConfigFile Ranks => config.KunlunTrialRanks;

    public async Task<string> ShowHomeAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return "❌请先注册角色";
        var aux = KunlunTrialStateHelper.Load(p);
        KunlunTrialStateHelper.EnsureDailyReset(aux, DateTimeOffset.UtcNow, Rules.ResetHour);
        var rank = ResolveRankName(aux.TrialRankId);
        var remain = aux.GmTrialUnlimited ? 999 : KunlunTrialStateHelper.DailyRemaining(aux, DailyLimit());
        var modes = string.Join("/", Rules.ResolveEnabledModes());
        var rewardTag = aux.MaxRankRewardClaimed ? "已领取" : "未领取";
        return $"""
            =====🗻昆仑试炼🗻=====
            🎖段位：{rank} ⭐{aux.TrialStars}
            📅今日剩余：{(aux.GmTrialUnlimited ? "无限(GM)" : $"{remain}/{DailyLimit()}")}
            🎁真传一次性奖励：{rewardTag}
            ⚔已开放：{modes}
            =================
            【试炼规则】【试炼记录】【试炼段位】
            【匹配试炼】【匹配试炼#1V1】【匹配试炼#2V2】【匹配试炼#3V3】
            【即时试炼】固定属性练习（不加减⭐）
            【取消试炼】【进入试炼】【移动试炼】【复活试炼】
            【消除试炼挂机惩罚】消耗绑定天晶×{Rules.BanLiftBoundTianjingCost}
            """;
    }

    public Task<string> ShowRulesAsync(CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;
        var modes = string.Join("、", Rules.ResolveEnabledModes());
        return Task.FromResult($"""
            =====试炼规则=====
            · 模式：{modes}（后台可配置开关）
            · 每日 {DailyLimit()} 次，开战扣次（匹配不扣）
            · 战斗 {Rules.BattleDurationSeconds / 60} 分钟 / 先达 {Rules.KillTarget} 杀；超时比总伤害
            · 仅段位⭐：胜加星/升段，负扣星；无试炼战功
            · 真传弟子首次达成：仙气×5（终生一次），之后星星冻结
            · 开放时间：全天 24 小时
            · 挂机：禁赛（不扣战功）；解除【消除试炼挂机惩罚】绑定天晶×{Rules.BanLiftBoundTianjingCost}
            · 【即时试炼】：固定公平属性，不加减⭐（仍扣每日次数）
            · 公平属性模板（装备/仙器/套装不参与）
            · A / A#编号 / 技能名 / 技能名#编号
            =================
            """);
    }

    public async Task<string> ShowRankAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return "❌请先注册角色";
        var aux = KunlunTrialStateHelper.Load(p);
        var rank = ResolveRankName(aux.TrialRankId);
        var frozen = KunlunTrialRankProgression.IsStarsFrozen(aux, Rules) ? "（真传已冻结）" : "";
        return $"""
            =====试炼段位=====
            🎖{rank} ⭐{aux.TrialStars}{frozen}
            🎁真传奖励：{(aux.MaxRankRewardClaimed ? "已领取" : "未领取")}
            """;
    }

    public async Task<string> ShowRecordsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return "❌请先注册角色";
        var aux = KunlunTrialStateHelper.Load(p);
        if (aux.TrialRecords.Count == 0) return "📜暂无试炼记录";
        var lines = aux.TrialRecords.Take(10).Select(r =>
            $"{r.AtUtc.ToOffset(TimeSpan.FromHours(8)):MM-dd HH:mm} {r.Mode} {(r.Won ? "胜" : "负")} 杀{r.MyKills}/死{r.MyDeaths} 伤{r.MyDamage} ⭐{(r.StarDelta >= 0 ? "+" : "")}{r.StarDelta}{(r.GotTrueDiscipleReward ? " 真传奖" : "")}{(r.WasAfk ? " 挂机" : "")}");
        return "=====试炼记录=====\n" + string.Join("\n", lines);
    }

    public Task<string> ShowMeritAsync(string wxId, CancellationToken cancellationToken = default) =>
        Task.FromResult("❌昆仑试炼无试炼战功；GM 请用【GM试炼战功】查看 debug 字段");

    public async Task<(bool Ok, string Reply)> StartMatchAsync(
        string wxId, string? mode, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, "❌请先注册角色");
        if (p.Level < config.Kunlun.MinPlayerLevel)
            return (false, $"❌需 Lv.{config.Kunlun.MinPlayerLevel} 方可试炼");

        var guard = await KunlunTrialActivityGuard.CheckCanStartTrialAsync(db, combatStore, wxId, cancellationToken);
        if (guard.Blocked) return (false, guard.Message);

        var m = string.IsNullOrWhiteSpace(mode)
            ? KunlunTrialModeHelper.ResolveDefaultMode(Rules)
            : KunlunTrialRulesConfigFile.NormalizeModeKey(mode);
        if (!KunlunTrialModeHelper.IsModeEnabled(Rules, m))
            return (false, $"❌{m} 暂未开放");

        var aux = KunlunTrialStateHelper.Load(p);
        KunlunTrialStateHelper.EnsureDailyReset(aux, DateTimeOffset.UtcNow, Rules.ResetHour);
        if (KunlunTrialStateHelper.IsBanned(aux, DateTimeOffset.UtcNow))
            return (false, $"❌试炼禁赛中，至 {aux.BannedUntil!.Value.ToOffset(TimeSpan.FromHours(8)):MM-dd HH:mm}");

        if (KunlunTrialStateHelper.IsQueueOrMatchActive(aux))
            return (false, "❌已在匹配中，请先取消试炼");

        var perSide = KunlunTrialModeHelper.PlayersPerSide(m);
        if (perSide == 1)
        {
            var ticket = new KunlunTrialMatchTicket
            {
                WxId = wxId,
                Mode = m,
                QueuedAt = DateTimeOffset.UtcNow,
                TrialRankId = aux.TrialRankId,
                PlayerLevel = p.Level
            };
            matchStore.Enqueue(ticket);
            aux.QueuedTrialId = $"{m}:{wxId}";
            aux.TrialMode = m;
            aux.QueuedAtUtc = ticket.QueuedAt;
            KunlunTrialStateHelper.Save(p, aux);
            await db.SaveChangesAsync(cancellationToken);
            TryMatchOneVsOne(wxId, m);
            return (true, $"🆗已加入{m}匹配（匹配不扣次数，【进入试炼】开战扣次）");
        }

        var pending = BuildInstantTeamMatch(wxId, m, p, aux);
        matchStore.SavePending(pending);
        aux.MatchedTrialId = pending.TrialId;
        aux.QueuedTrialId = null;
        aux.TrialMode = m;
        KunlunTrialStateHelper.Save(p, aux);
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🆗{m}已就绪（AI 补位），请【进入试炼】开战");
    }

    public async Task<(bool Ok, string Reply)> CancelMatchAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, "❌请先注册角色");
        var aux = KunlunTrialStateHelper.Load(p);
        if (combatStore.GetCombatByWxId(wxId) is not null)
            return (false, "❌已开战，无法取消");
        matchStore.TryDequeue(aux.TrialMode, wxId, out _);
        if (!string.IsNullOrEmpty(aux.MatchedTrialId))
            matchStore.RemovePending(aux.MatchedTrialId);
        aux.QueuedTrialId = null;
        aux.MatchedTrialId = null;
        aux.QueuedAtUtc = null;
        KunlunTrialStateHelper.Save(p, aux);
        await db.SaveChangesAsync(cancellationToken);
        return (true, "✅已取消试炼匹配");
    }

    public async Task<(bool Ok, string Reply)> StartInstantTrialAsync(string wxId, CancellationToken cancellationToken = default)
    {
        if (!Rules.InstantTrialEnabled)
            return (false, "❌即时试炼暂未开放");
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, "❌请先注册角色");
        if (p.Level < config.Kunlun.MinPlayerLevel)
            return (false, $"❌需 Lv.{config.Kunlun.MinPlayerLevel} 方可试炼");

        var guard = await KunlunTrialActivityGuard.CheckCanStartTrialAsync(db, combatStore, wxId, cancellationToken);
        if (guard.Blocked) return (false, guard.Message);

        var aux = KunlunTrialStateHelper.Load(p);
        KunlunTrialStateHelper.EnsureDailyReset(aux, DateTimeOffset.UtcNow, Rules.ResetHour);
        if (KunlunTrialStateHelper.IsBanned(aux, DateTimeOffset.UtcNow))
            return (false, $"❌试炼禁赛中，至 {aux.BannedUntil!.Value.ToOffset(TimeSpan.FromHours(8)):MM-dd HH:mm}");
        if (KunlunTrialStateHelper.IsQueueOrMatchActive(aux))
            return (false, "❌已在匹配中，请先取消试炼");

        var pending = BuildInstantTeamMatch(wxId, "1V1", p, aux);
        pending.SkipStarProgression = true;
        matchStore.SavePending(pending);
        aux.MatchedTrialId = pending.TrialId;
        aux.QueuedTrialId = null;
        aux.TrialMode = "1V1";
        KunlunTrialStateHelper.Save(p, aux);
        await db.SaveChangesAsync(cancellationToken);
        return (true, "🆗即时试炼已就绪（固定属性、不加减⭐），请【进入试炼】开战");
    }

    public async Task<(bool Ok, string Reply)> ClearTrialAfkBanAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, "❌请先注册角色");
        var aux = KunlunTrialStateHelper.Load(p);
        if (aux.BannedUntil is null || aux.BannedUntil <= DateTimeOffset.UtcNow)
            return (false, "❌当前没有试炼禁赛");
        var cost = Rules.BanLiftBoundTianjingCost;
        if (p.BoundTianJing < cost)
            return (false, $"需要绑定天晶×{cost}");
        p.BoundTianJing -= cost;
        aux.BannedUntil = null;
        KunlunTrialStateHelper.Save(p, aux);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"✅已解除试炼禁赛（消耗绑定天晶×{cost}）");
    }

    public async Task<(bool Ok, string Reply)> EnterTrialAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "❌请先注册角色");

        var aux = KunlunTrialStateHelper.Load(p);
        var existing = combatStore.GetCombatByWxId(wxId)
            ?? (string.IsNullOrEmpty(aux.MatchedTrialId) ? null : combatStore.GetCombat(aux.MatchedTrialId));
        if (existing is { Settled: false })
            return await JoinExistingCombatAsync(p, aux, existing, cancellationToken);

        var guard = await KunlunTrialActivityGuard.CheckCanStartTrialAsync(db, combatStore, wxId, cancellationToken);
        if (guard.Blocked) return (false, guard.Message);

        if (string.IsNullOrEmpty(aux.MatchedTrialId))
            return (false, "❌请先匹配试炼");
        var pending = matchStore.GetPending(aux.MatchedTrialId);
        if (pending is null) return (false, "❌匹配已过期，请重新匹配");

        KunlunTrialStateHelper.EnsureDailyReset(aux, DateTimeOffset.UtcNow, Rules.ResetHour);
        if (!aux.GmTrialUnlimited && KunlunTrialStateHelper.DailyRemaining(aux, DailyLimit()) <= 0)
            return (false, "❌今日试炼次数已用完");

        var combat = BuildCombat(pending, p);
        combat.StartUtc = DateTimeOffset.UtcNow;
        foreach (var part in combat.Participants)
        {
            part.Phase = KunlunTrialParticipantPhase.Alive;
            part.EnteredBattleAt = combat.StartUtc;
        }
        combatStore.SaveCombat(combat);
        ConsumeEntryIfNeeded(p, aux);
        aux.ActiveTrialId = combat.TrialId;
        aux.CombatLocked = true;
        aux.MatchedTrialId = combat.TrialId;
        aux.QueuedTrialId = null;
        KunlunTrialStateHelper.Save(p, aux);
        matchStore.RemovePending(pending.TrialId);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("kunlun-trial battle_start {TrialId} wx={WxId} mode={Mode}", combat.TrialId, wxId, combat.Mode);
        return (true, "🆗进入昆仑试炼！发送 A 或技能攻击；【移动试炼】【复活试炼】");
    }

    private async Task<(bool Ok, string Reply)> JoinExistingCombatAsync(
        PlayerEntity p, KunlunTrialAuxState aux, KunlunTrialCombatInstance combat, CancellationToken ct)
    {
        var part = combat.Participants.FirstOrDefault(x => x.WxId == p.WxId);
        if (part is null) return (false, "❌未找到参战席位");
        KunlunTrialStateHelper.EnsureDailyReset(aux, DateTimeOffset.UtcNow, Rules.ResetHour);
        if (!aux.EntryConsumed)
        {
            if (!aux.GmTrialUnlimited && KunlunTrialStateHelper.DailyRemaining(aux, DailyLimit()) <= 0)
                return (false, "❌今日试炼次数已用完");
            ConsumeEntryIfNeeded(p, aux);
        }
        part.Phase = KunlunTrialParticipantPhase.Alive;
        part.EnteredBattleAt ??= DateTimeOffset.UtcNow;
        aux.ActiveTrialId = combat.TrialId;
        aux.CombatLocked = true;
        KunlunTrialStateHelper.Save(p, aux);
        combatStore.SaveCombat(combat);
        await db.SaveChangesAsync(ct);
        return (true, "🆗已进入进行中的昆仑试炼");
    }

    private static void ConsumeEntryIfNeeded(PlayerEntity p, KunlunTrialAuxState aux)
    {
        if (aux.EntryConsumed) return;
        aux.DailyEntriesUsed++;
        aux.EntryConsumed = true;
        KunlunTrialStateHelper.Save(p, aux);
    }

    public void TickMatchmaking(DateTimeOffset now)
    {
        foreach (var mode in Rules.ResolveEnabledModes())
        {
            if (KunlunTrialModeHelper.PlayersPerSide(mode) > 1) continue;
            foreach (var ticket in matchStore.SnapshotQueue(mode).ToList())
            {
                if (string.IsNullOrEmpty(ticket.WxId)) continue;
                if (matchStore.FindPendingByWxId(ticket.WxId) is not null) continue;
                var opponent = matchStore.TryTakeOpponent(mode, ticket.WxId!);
                if (opponent is not null)
                {
                    CreatePendingOneVsOne(mode, ticket, opponent, now);
                    continue;
                }
                if (Rules.AllowAiFill &&
                    (now - ticket.QueuedAt).TotalSeconds >= Rules.MatchAiFillSeconds)
                {
                    matchStore.TryDequeue(mode, ticket.WxId!, out _);
                    CreatePendingOneVsOne(mode, ticket, BuildAiTicket(mode, ticket), now);
                }
            }
        }
    }

    private void TryMatchOneVsOne(string wxId, string mode)
    {
        var now = DateTimeOffset.UtcNow;
        var self = matchStore.SnapshotQueue(mode).FirstOrDefault(t => t.WxId == wxId);
        if (self is null) return;
        var opponent = matchStore.TryTakeOpponent(mode, wxId);
        if (opponent is not null)
            CreatePendingOneVsOne(mode, self, opponent, now);
    }

    private void CreatePendingOneVsOne(string mode, KunlunTrialMatchTicket a, KunlunTrialMatchTicket b, DateTimeOffset now)
    {
        var trialId = Guid.NewGuid().ToString("N")[..12];
        var roster = new List<KunlunTrialRosterMember>
        {
            ToRoster(a, "A", 1),
            ToRoster(b, "B", 1)
        };
        var pending = new KunlunTrialPendingMatch
        {
            TrialId = trialId,
            Mode = mode,
            CreatedUtc = now,
            Roster = roster,
            Tickets = [a, b]
        };
        matchStore.SavePending(pending);
        PersistMatchedPlayersAsync(pending, trialId).GetAwaiter().GetResult();
    }

    private KunlunTrialPendingMatch BuildInstantTeamMatch(string wxId, string mode, PlayerEntity human, KunlunTrialAuxState aux)
    {
        var perSide = KunlunTrialModeHelper.PlayersPerSide(mode);
        var trialId = Guid.NewGuid().ToString("N")[..12];
        var roster = new List<KunlunTrialRosterMember>();
        roster.Add(new KunlunTrialRosterMember
        {
            WxId = wxId,
            IsAi = false,
            Side = "A",
            Slot = 1,
            TrialRankId = aux.TrialRankId,
            PlayerLevel = human.Level
        });
        for (var slot = 2; slot <= perSide; slot++)
            roster.Add(BuildAiRoster(mode, "A", slot, aux.TrialRankId, human.Level));
        for (var slot = 1; slot <= perSide; slot++)
            roster.Add(BuildAiRoster(mode, "B", slot, aux.TrialRankId, human.Level));
        return new KunlunTrialPendingMatch
        {
            TrialId = trialId,
            Mode = mode,
            CreatedUtc = DateTimeOffset.UtcNow,
            Roster = roster
        };
    }

    private static KunlunTrialRosterMember BuildAiRoster(string mode, string side, int slot, int rankId, int level) =>
        new()
        {
            WxId = null,
            IsAi = true,
            Side = side,
            Slot = slot,
            TrialRankId = Math.Max(1, rankId + Random.Shared.Next(-1, 2)),
            PlayerLevel = level
        };

    private static KunlunTrialRosterMember ToRoster(KunlunTrialMatchTicket t, string side, int slot) =>
        new()
        {
            WxId = t.WxId,
            IsAi = t.IsAi,
            Side = side,
            Slot = slot,
            TrialRankId = t.TrialRankId,
            PlayerLevel = t.PlayerLevel
        };

    private KunlunTrialMatchTicket BuildAiTicket(string mode, KunlunTrialMatchTicket human) =>
        new()
        {
            WxId = null,
            IsAi = true,
            Mode = mode,
            QueuedAt = DateTimeOffset.UtcNow,
            TrialRankId = human.TrialRankId,
            PlayerLevel = human.PlayerLevel
        };

    private async Task PersistMatchedPlayersAsync(KunlunTrialPendingMatch pending, string trialId)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var scopedDb = scope.ServiceProvider.GetRequiredService<XiuxianDbContext>();
            foreach (var m in pending.Roster.Where(x => !string.IsNullOrEmpty(x.WxId)))
            {
                var pl = await scopedDb.Players.FirstOrDefaultAsync(x => x.WxId == m.WxId);
                if (pl is null) continue;
                var aux = KunlunTrialStateHelper.Load(pl);
                aux.MatchedTrialId = trialId;
                aux.QueuedTrialId = null;
                KunlunTrialStateHelper.Save(pl, aux);
            }
            await scopedDb.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "kunlun-trial pending persist failed");
        }
    }

    private KunlunTrialCombatInstance BuildCombat(KunlunTrialPendingMatch pending, PlayerEntity anchor)
    {
        var stats = Rules.FairTemplate;
        var combat = new KunlunTrialCombatInstance
        {
            TrialId = pending.TrialId,
            Mode = pending.Mode,
            CreatedUtc = DateTimeOffset.UtcNow,
            SkipStarProgression = pending.SkipStarProgression
        };
        foreach (var m in pending.Roster)
        {
            var scale = pending.SkipStarProgression ? 1.0 : 1.0 + m.TrialRankId * 0.02;
            var name = m.IsAi
                ? $"试炼道友{m.Side}{m.Slot}"
                : (string.Equals(m.WxId, anchor.WxId, StringComparison.Ordinal) ? anchor.NickName : null)
                  ?? m.WxId ?? "道友";
            combat.Participants.Add(new KunlunTrialCombatParticipant
            {
                WxId = m.WxId,
                IsAi = m.IsAi,
                DisplayName = name,
                Side = m.Side,
                Slot = m.Slot,
                Hp = (long)(stats.Hp * scale),
                MaxHp = (long)(stats.Hp * scale),
                Attack = (long)(stats.Attack * scale),
                Defense = (long)(stats.Defense * scale),
                Phase = KunlunTrialParticipantPhase.Waiting
            });
        }
        return combat;
    }

    private int DailyLimit() =>
        Ranks.DailyAttempts > 0 ? Ranks.DailyAttempts : Rules.DailyLimit;

    private string ResolveRankName(int rankId) =>
        Ranks.Ranks.FirstOrDefault(r => r.Id == rankId)?.Name ?? $"段位{rankId}";

    private async Task<PlayerEntity?> RequirePlayerAsync(string wxId, CancellationToken ct) =>
        await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
}
