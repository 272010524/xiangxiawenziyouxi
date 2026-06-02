using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Abstractions.Kunlun;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Players;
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
        return $"""
            =====🗻昆仑试炼🗻=====
            🎖段位：{rank} ⭐{aux.TrialStars}
            🏅试炼战功：{aux.TrialMerit}
            📅今日剩余：{(aux.GmTrialUnlimited ? "无限(GM)" : $"{remain}/{DailyLimit()}")}
            ⚔模式：1V1（2V2/3V3 暂未开放）
            =================
            【试炼规则】【试炼记录】【试炼战功】
            【匹配试炼】【取消试炼】【进入试炼】
            【移动试炼】【复活试炼】
            """;
    }

    public Task<string> ShowRulesAsync(CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;
        return Task.FromResult($"""
            =====试炼规则=====
            · 每日 {DailyLimit()} 次（进入试炼时扣除）
            · 战斗 {Rules.BattleDurationSeconds / 60} 分钟 / 先达 {Rules.KillTarget} 杀获胜
            · 胜利 +{Rules.WinTrialMerit} 试炼战功；失败不扣；挂机扣 {Rules.AfkPenaltyMerit}
            · 公平属性（装备/仙器/套装不参与）
            · 平A：A / A#编号；技能：技能名 / 技能名#编号
            =================
            """);
    }

    public async Task<string> ShowRecordsAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return "❌请先注册角色";
        var aux = KunlunTrialStateHelper.Load(p);
        if (aux.TrialRecords.Count == 0) return "📜暂无试炼记录";
        var lines = aux.TrialRecords.Take(10).Select(r =>
            $"{r.AtUtc.ToOffset(TimeSpan.FromHours(8)):MM-dd HH:mm} {(r.Won ? "胜" : "负")} 杀{r.MyKills} 伤{r.MyDamage} 战功{(r.MeritDelta >= 0 ? "+" : "")}{r.MeritDelta}{(r.WasAfk ? " 挂机" : "")}");
        return "=====试炼记录=====\n" + string.Join("\n", lines);
    }

    public async Task<string> ShowMeritAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return "❌请先注册角色";
        var aux = KunlunTrialStateHelper.Load(p);
        return $"🏅当前试炼战功：{aux.TrialMerit}";
    }

    public async Task<(bool Ok, string Reply)> StartMatchAsync(
        string wxId, string? mode, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, "❌请先注册角色");
        if (p.Level < config.Kunlun.MinPlayerLevel)
            return (false, $"❌需 Lv.{config.Kunlun.MinPlayerLevel} 方可试炼");

        var m = NormalizeMode(mode);
        if (!Rules.OpenModes.Contains(m, StringComparer.OrdinalIgnoreCase))
            return (false, "❌该模式暂未开放（MVP 仅 1V1）");

        var aux = KunlunTrialStateHelper.Load(p);
        KunlunTrialStateHelper.EnsureDailyReset(aux, DateTimeOffset.UtcNow, Rules.ResetHour);
        if (!aux.GmTrialUnlimited && KunlunTrialStateHelper.DailyRemaining(aux, DailyLimit()) <= 0)
            return (false, "❌今日试炼次数已用完");

        if (combatStore.GetCombatByWxId(wxId) is not null)
            return (false, "❌已在试炼战斗中");
        if (KunlunTrialStateHelper.IsQueueOrMatchActive(aux))
            return (false, "❌已在匹配中，请先取消试炼");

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

        TryMatchImmediate(wxId, m);
        logger.LogInformation("kunlun-trial match enqueue {WxId} mode={Mode}", wxId, m);
        return (true, $"🆗已加入{m.ToUpperInvariant()}匹配，请发送【进入试炼】开战（超时将 AI 补位）");
    }

    public async Task<(bool Ok, string Reply)> CancelMatchAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, "❌请先注册角色");
        var aux = KunlunTrialStateHelper.Load(p);
        if (combatStore.GetCombatByWxId(wxId) is not null)
            return (false, "❌已在战斗中，无法取消匹配");
        var mode = aux.TrialMode;
        matchStore.TryDequeue(mode, wxId, out _);
        if (!string.IsNullOrEmpty(aux.MatchedTrialId))
            matchStore.RemovePending(aux.MatchedTrialId);
        aux.QueuedTrialId = null;
        aux.MatchedTrialId = null;
        aux.QueuedAtUtc = null;
        KunlunTrialStateHelper.Save(p, aux);
        await db.SaveChangesAsync(cancellationToken);
        return (true, "✅已取消试炼匹配");
    }

    public async Task<(bool Ok, string Reply)> EnterTrialAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "❌请先注册角色");
        var aux = KunlunTrialStateHelper.Load(p);
        if (string.IsNullOrEmpty(aux.MatchedTrialId))
            return (false, "❌请先匹配试炼");
        var pending = matchStore.GetPending(aux.MatchedTrialId);
        if (pending is null || !pending.ReadyToEnter)
            return (false, "❌对手未就绪，请稍候");
        if (combatStore.GetCombat(aux.MatchedTrialId) is { Settled: false })
            return (false, "❌试炼已开始");

        KunlunTrialStateHelper.EnsureDailyReset(aux, DateTimeOffset.UtcNow, Rules.ResetHour);
        if (!aux.GmTrialUnlimited && KunlunTrialStateHelper.DailyRemaining(aux, DailyLimit()) <= 0)
            return (false, "❌今日试炼次数已用完");
        if (!aux.EntryConsumed)
        {
            aux.DailyEntriesUsed++;
            aux.EntryConsumed = true;
        }

        var combat = BuildCombat(pending, p);
        combat.StartUtc = DateTimeOffset.UtcNow;
        foreach (var part in combat.Participants)
        {
            part.Phase = KunlunTrialParticipantPhase.Alive;
            part.EnteredBattleAt = combat.StartUtc;
        }
        combatStore.SaveCombat(combat);
        aux.ActiveTrialId = combat.TrialId;
        aux.CombatLocked = true;
        aux.QueuedTrialId = null;
        KunlunTrialStateHelper.Save(p, aux);

        foreach (var t in pending.Tickets.Where(x => !string.IsNullOrEmpty(x.WxId)))
        {
            if (string.Equals(t.WxId, wxId, StringComparison.Ordinal)) continue;
            var other = await db.Players.FirstOrDefaultAsync(x => x.WxId == t.WxId, cancellationToken);
            if (other is null) continue;
            var oAux = KunlunTrialStateHelper.Load(other);
            oAux.ActiveTrialId = combat.TrialId;
            oAux.CombatLocked = true;
            oAux.MatchedTrialId = combat.TrialId;
            foreach (var part in combat.Participants.Where(x => x.WxId == t.WxId))
            {
                part.Phase = KunlunTrialParticipantPhase.Alive;
                part.EnteredBattleAt = combat.StartUtc;
            }
            KunlunTrialStateHelper.Save(other, oAux);
        }

        matchStore.RemovePending(pending.TrialId);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("kunlun-trial start {TrialId} wx={WxId}", combat.TrialId, wxId);
        return (true, "🆗进入昆仑试炼！发送 A 或技能名攻击，【移动试炼】【复活试炼】");
    }

    public void TickMatchmaking(DateTimeOffset now)
    {
        foreach (var mode in Rules.OpenModes)
        {
            var queue = matchStore.SnapshotQueue(mode);
            foreach (var ticket in queue.ToList())
            {
                if (matchStore.FindPendingByWxId(ticket.WxId) is not null) continue;
                var opponent = matchStore.TryTakeOpponent(mode, ticket.WxId);
                if (opponent is not null)
                {
                    CreatePendingMatch(mode, ticket, opponent, now);
                    continue;
                }
                if (Rules.AllowAiFill && (now - ticket.QueuedAt).TotalSeconds >= Rules.MatchAiFillSeconds)
                {
                    matchStore.TryDequeue(mode, ticket.WxId, out _);
                    var ai = BuildAiTicket(mode, ticket);
                    CreatePendingMatch(mode, ticket, ai, now);
                }
            }
        }
    }

    private void TryMatchImmediate(string wxId, string mode)
    {
        var now = DateTimeOffset.UtcNow;
        var self = matchStore.SnapshotQueue(mode).FirstOrDefault(t => t.WxId == wxId);
        if (self is null) return;
        var opponent = matchStore.TryTakeOpponent(mode, wxId);
        if (opponent is not null)
            CreatePendingMatch(mode, self, opponent, now);
    }

    private void CreatePendingMatch(string mode, KunlunTrialMatchTicket a, KunlunTrialMatchTicket b, DateTimeOffset now)
    {
        var trialId = Guid.NewGuid().ToString("N")[..12];
        var pending = new KunlunTrialPendingMatch
        {
            TrialId = trialId,
            Mode = mode,
            CreatedUtc = now,
            ReadyToEnter = true,
            Tickets = [a, b]
        };
        matchStore.SavePending(pending);
        PersistMatchedPlayersAsync(pending, trialId).GetAwaiter().GetResult();
    }

    private async Task PersistMatchedPlayersAsync(KunlunTrialPendingMatch pending, string trialId)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var scopedDb = scope.ServiceProvider.GetRequiredService<XiuxianDbContext>();
            foreach (var t in pending.Tickets.Where(x => !string.IsNullOrEmpty(x.WxId)))
            {
                var p = await scopedDb.Players.FirstOrDefaultAsync(x => x.WxId == t.WxId);
                if (p is null) continue;
                var aux = KunlunTrialStateHelper.Load(p);
                aux.MatchedTrialId = trialId;
                aux.QueuedTrialId = null;
                KunlunTrialStateHelper.Save(p, aux);
            }
            await scopedDb.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "kunlun-trial pending persist failed");
        }
    }

    private KunlunTrialMatchTicket BuildAiTicket(string mode, KunlunTrialMatchTicket human) =>
        new()
        {
            WxId = null,
            IsAi = true,
            Mode = mode,
            QueuedAt = DateTimeOffset.UtcNow,
            TrialRankId = Math.Max(1, human.TrialRankId + Random.Shared.Next(-1, 2)),
            PlayerLevel = human.PlayerLevel
        };

    private KunlunTrialCombatInstance BuildCombat(KunlunTrialPendingMatch pending, PlayerEntity humanPlayer)
    {
        var stats = Rules.FairStats;
        var combat = new KunlunTrialCombatInstance
        {
            TrialId = pending.TrialId,
            Mode = pending.Mode,
            CreatedUtc = DateTimeOffset.UtcNow
        };
        var slot = 1;
        foreach (var t in pending.Tickets)
        {
            var isAi = string.IsNullOrEmpty(t.WxId);
            var side = slot == 1 ? "A" : "B";
            var name = isAi ? $"试炼道友{slot}" : (humanPlayer.NickName ?? t.WxId![..Math.Min(6, t.WxId.Length)]);
            combat.Participants.Add(new KunlunTrialCombatParticipant
            {
                WxId = t.WxId,
                IsAi = isAi,
                DisplayName = name,
                Side = side,
                Slot = 1,
                Hp = stats.Hp,
                MaxHp = stats.Hp,
                Attack = stats.Attack,
                Defense = stats.Defense,
                Phase = KunlunTrialParticipantPhase.Waiting
            });
            slot++;
        }
        return combat;
    }

    private int DailyLimit() =>
        Ranks.DailyAttempts > 0 ? Ranks.DailyAttempts : Rules.DailyLimit;

    private string NormalizeMode(string? mode)
    {
        if (string.IsNullOrWhiteSpace(mode)) return Rules.DefaultMode;
        var m = mode.Trim().ToLowerInvariant().Replace("v", "v");
        return m switch
        {
            "1" or "1v1" => "1v1",
            "2" or "2v2" => "2v2",
            "3" or "3v3" => "3v3",
            _ => mode.Trim().ToLowerInvariant()
        };
    }

    private string ResolveRankName(int rankId) =>
        Ranks.Ranks.FirstOrDefault(r => r.Id == rankId)?.Name ?? $"段位{rankId}";

    private async Task<PlayerEntity?> RequirePlayerAsync(string wxId, CancellationToken ct) =>
        await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
}
