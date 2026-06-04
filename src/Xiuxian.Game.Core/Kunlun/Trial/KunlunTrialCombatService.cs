using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Abstractions.Kunlun;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Battlefield;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Kunlun.Trial;

public sealed class KunlunTrialCombatService(
    XiuxianDbContext db,
    GameConfigStore config,
    KunlunTrialCombatStore combatStore,
    IServiceScopeFactory scopeFactory,
    ILogger<KunlunTrialCombatService> logger) : IKunlunTrialCombatService
{
    private static readonly HashSet<string> AllowedDuringCombat = new(StringComparer.Ordinal)
    {
        "移动试炼", "复活试炼", "昆仑试炼", "试炼记录", "试炼段位", "试炼规则"
    };

    private KunlunTrialRulesConfigFile Rules => config.KunlunTrialRules;

    public Task<bool> IsInTrialCombatAsync(string wxId, CancellationToken cancellationToken = default) =>
        Task.FromResult(combatStore.GetCombatByWxId(wxId) is { Settled: false });

    public async Task<bool> IsTrialLockedAsync(string wxId, CancellationToken cancellationToken = default)
    {
        if (combatStore.GetCombatByWxId(wxId) is { Settled: false }) return true;
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        return p is not null && KunlunTrialStateHelper.Load(p).CombatLocked;
    }

    public bool IsAllowedCommandDuringCombat(string commandName) =>
        AllowedDuringCombat.Contains(commandName);

    public bool LooksLikeCombatInput(string inputText) =>
        BattlefieldCombatActionParser.TryParse(inputText, out _);

    public async Task<(bool Handled, string? Reply)> TryHandleCombatInputAsync(
        string wxId, string inputText, CancellationToken cancellationToken = default)
    {
        var combat = combatStore.GetCombatByWxId(wxId);
        if (combat is null || combat.Settled) return (false, null);
        var self = combat.Participants.FirstOrDefault(p => p.WxId == wxId);
        if (self is null) return (false, null);
        if (self.Phase == KunlunTrialParticipantPhase.AfkControlled)
            return (true, "⚔你已被判定挂机");
        if (!BattlefieldCombatActionParser.TryParse(inputText, out var action))
            return (false, null);
        if (self.Phase == KunlunTrialParticipantPhase.Dead)
            return (true, "❌你已死亡，请先【复活试炼】");
        if (self.Phase != KunlunTrialParticipantPhase.Alive)
            return (true, "❌当前无法攻击");
        await ExecuteAttackAsync(combat, self, action, cancellationToken);
        return (true, null);
    }

    public Task<(bool Ok, string Reply)> MoveTrialAsync(string wxId, CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;
        var combat = combatStore.GetCombatByWxId(wxId);
        if (combat is null) return Task.FromResult((false, "❌当前不在试炼战斗中"));
        var p = combat.Participants.FirstOrDefault(x => x.WxId == wxId);
        if (p is null) return Task.FromResult((false, "❌未找到参战者"));
        if (p.Phase == KunlunTrialParticipantPhase.Dead)
            return Task.FromResult((false, "❌死亡中请先复活"));
        var now = DateTimeOffset.UtcNow;
        if (p.MoveEndsAt is not null && now < p.MoveEndsAt)
        {
            var sec = (int)Math.Ceiling((p.MoveEndsAt.Value - now).TotalSeconds);
            return Task.FromResult((true, $"🕐移动中，剩余{sec}秒"));
        }
        p.Phase = KunlunTrialParticipantPhase.Moving;
        p.MoveEndsAt = now.AddSeconds(Rules.MoveSeconds);
        p.Phase = KunlunTrialParticipantPhase.Alive;
        combatStore.SaveCombat(combat);
        return Task.FromResult((true, "🆗移动试炼成功"));
    }

    public Task<(bool Ok, string Reply)> ReviveTrialAsync(string wxId, CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;
        var combat = combatStore.GetCombatByWxId(wxId);
        if (combat is null) return Task.FromResult((false, "❌当前不在试炼战斗中"));
        var p = combat.Participants.FirstOrDefault(x => x.WxId == wxId);
        if (p is null) return Task.FromResult((false, "❌未找到参战者"));
        if (p.Phase != KunlunTrialParticipantPhase.Dead)
            return Task.FromResult((false, "❌你未死亡"));
        var now = DateTimeOffset.UtcNow;
        p.Phase = KunlunTrialParticipantPhase.Reviving;
        p.ReviveEndsAt = now.AddSeconds(Rules.ReviveSeconds);
        p.Hp = p.MaxHp / 2;
        p.Phase = KunlunTrialParticipantPhase.Alive;
        combatStore.SaveCombat(combat);
        return Task.FromResult((true, $"🆗复活试炼成功（{Rules.ReviveSeconds}秒）"));
    }

    public void Tick(DateTimeOffset now)
    {
        foreach (var combat in combatStore.GetAllCombats().ToList())
            TickCombat(combat, now);
    }

    private void TickCombat(KunlunTrialCombatInstance combat, DateTimeOffset now)
    {
        if (combat.Settled) return;
        if (combat.StartUtc is null) return;

        foreach (var ai in combat.Participants.Where(p => p.IsAi && p.Phase == KunlunTrialParticipantPhase.Alive))
            TryAiAttack(combat, ai, now);

        foreach (var p in combat.Participants.Where(x => !x.IsAi && x.EnteredBattleAt is not null))
            CheckAfk(combat, p, now);

        if (combat.TeamAKills >= Rules.KillTarget)
            combat.Outcome = KunlunTrialOutcome.SideAWins;
        else if (combat.TeamBKills >= Rules.KillTarget)
            combat.Outcome = KunlunTrialOutcome.SideBWins;
        else if (now >= combat.StartUtc.Value.AddSeconds(Rules.BattleDurationSeconds))
            combat.Outcome = ResolveTimeout(combat);

        if (combat.Outcome != KunlunTrialOutcome.Pending)
        {
            combat.EndUtc = now;
            combat.Settled = true;
            combatStore.SaveCombat(combat);
            SettleAsync(combat).GetAwaiter().GetResult();
        }
        else
            combatStore.SaveCombat(combat);
    }

    private void TryAiAttack(KunlunTrialCombatInstance combat, KunlunTrialCombatParticipant ai, DateTimeOffset now)
    {
        if (!CanAttack(ai, now, basic: true)) return;
        var targets = GetEnemies(combat, ai.Side).Where(t => t.Hp > 0).ToList();
        if (targets.Count == 0) return;
        var target = targets[Random.Shared.Next(targets.Count)];
        ApplyHit(combat, ai, target, now, basic: true);
    }

    private async Task ExecuteAttackAsync(
        KunlunTrialCombatInstance combat,
        KunlunTrialCombatParticipant attacker,
        BattlefieldCombatAction action,
        CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var basic = action.IsBasicAttack;
        if (!CanAttack(attacker, now, basic)) return;
        var targets = GetEnemies(combat, attacker.Side).Where(t => t.Hp > 0).ToList();
        if (targets.Count == 0) return;
        var target = action.TargetSlot is { } slot
            ? targets.FirstOrDefault(t => t.Slot == slot) ?? targets[0]
            : targets[Random.Shared.Next(targets.Count)];
        attacker.LastGlobalAttackAt = now;
        if (basic) attacker.LastBasicAttackAt = now;
        attacker.LastEffectiveAttackAt = now;
        ApplyHit(combat, attacker, target, now, basic);
        combatStore.SaveCombat(combat);
        if (combat.Outcome != KunlunTrialOutcome.Pending)
            await SettleAsync(combat);
        await Task.CompletedTask;
    }

    private bool CanAttack(KunlunTrialCombatParticipant p, DateTimeOffset now, bool basic)
    {
        if (p.LastGlobalAttackAt is not null &&
            (now - p.LastGlobalAttackAt.Value).TotalSeconds < Rules.GlobalAttackIntervalSeconds)
            return false;
        if (basic && p.LastBasicAttackAt is not null &&
            (now - p.LastBasicAttackAt.Value).TotalSeconds < Rules.BasicAttackCooldownSeconds)
            return false;
        return true;
    }

    private void ApplyHit(KunlunTrialCombatInstance combat, KunlunTrialCombatParticipant attacker,
        KunlunTrialCombatParticipant target, DateTimeOffset now, bool basic)
    {
        var profile = CombatEngagementProfile.For(CombatMode.Arena);
        var turn = CombatTurnResolver.Resolve(attacker.Attack, target.Attack, null, profile);
        var dmg = Math.Max(1, turn.DamageDealt);
        target.Hp = Math.Max(0, target.Hp - dmg);
        attacker.DamageDealt += dmg;
        target.DamageTaken += dmg;
        if (target.Hp <= 0)
        {
            target.Phase = KunlunTrialParticipantPhase.Dead;
            attacker.PlayerKills++;
            if (attacker.Side == "A") combat.TeamAKills++;
            else combat.TeamBKills++;
        }
        if (combat.TeamAKills >= Rules.KillTarget)
            combat.Outcome = KunlunTrialOutcome.SideAWins;
        else if (combat.TeamBKills >= Rules.KillTarget)
            combat.Outcome = KunlunTrialOutcome.SideBWins;
    }

    private void CheckAfk(KunlunTrialCombatInstance combat, KunlunTrialCombatParticipant p, DateTimeOffset now)
    {
        if (p.AfkStrikeApplied || p.EnteredBattleAt is null) return;
        if ((now - p.EnteredBattleAt.Value).TotalSeconds < Rules.AfkNoAttackSeconds) return;
        if (p.LastEffectiveAttackAt is not null &&
            (now - p.LastEffectiveAttackAt.Value).TotalSeconds < Rules.AfkNoAttackSeconds)
            return;
        p.AfkStrikeApplied = true;
        p.Phase = KunlunTrialParticipantPhase.AfkControlled;
    }

    private static KunlunTrialOutcome ResolveTimeout(KunlunTrialCombatInstance combat)
    {
        var aDmg = combat.Participants.Where(p => p.Side == "A").Sum(p => p.DamageDealt);
        var bDmg = combat.Participants.Where(p => p.Side == "B").Sum(p => p.DamageDealt);
        if (aDmg > bDmg) return KunlunTrialOutcome.SideAWins;
        if (bDmg > aDmg) return KunlunTrialOutcome.SideBWins;
        return KunlunTrialOutcome.Draw;
    }

    private static List<KunlunTrialCombatParticipant> GetEnemies(KunlunTrialCombatInstance combat, string side)
    {
        var enemy = side == "A" ? "B" : "A";
        return combat.Participants.Where(p => p.Side == enemy).ToList();
    }

    private async Task SettleAsync(KunlunTrialCombatInstance combat)
    {
        using var scope = scopeFactory.CreateScope();
        var scopedDb = scope.ServiceProvider.GetRequiredService<XiuxianDbContext>();
        var ranks = config.KunlunTrialRanks;
        var rules = Rules;
        var now = DateTimeOffset.UtcNow;
        foreach (var part in combat.Participants.Where(p => !string.IsNullOrEmpty(p.WxId)))
        {
            var p = await scopedDb.Players.FirstOrDefaultAsync(x => x.WxId == part.WxId);
            if (p is null) continue;
            var aux = KunlunTrialStateHelper.Load(p);
            KunlunTrialStateHelper.EnsureDailyReset(aux, now, rules.ResetHour);
            var won = combat.Outcome switch
            {
                KunlunTrialOutcome.SideAWins => part.Side == "A",
                KunlunTrialOutcome.SideBWins => part.Side == "B",
                _ => false
            };

            string rewardLine = "";
            KunlunTrialStarResult? starResult = null;
            if (!part.AfkStrikeApplied && !combat.SkipStarProgression)
            {
                starResult = KunlunTrialRankProgression.ApplyBattleOutcome(aux, won, ranks, rules);
                if (starResult.GrantedTrueDiscipleReward)
                    rewardLine = KunlunTrialRankProgression.GrantTrueDiscipleReward(p, aux, rules);
            }
            else if (!rules.Afk.DeductMerit)
                KunlunTrialRankProgression.ApplyAfkBan(aux, rules, now);

            var remain = aux.GmTrialUnlimited
                ? 999
                : KunlunTrialStateHelper.DailyRemaining(aux, DailyLimit());
            var summary = BuildSettlementSummary(combat, part, won, starResult, rewardLine, remain);
            KunlunTrialStateHelper.PushRecord(aux, new KunlunTrialRecordEntry
            {
                AtUtc = now,
                Won = won,
                MyKills = part.PlayerKills,
                MyDeaths = CountDeaths(combat, part),
                MyDamage = part.DamageDealt,
                Mode = combat.Mode,
                WasAfk = part.AfkStrikeApplied,
                StarDelta = starResult?.StarDelta ?? 0,
                RankDelta = starResult?.RankDelta ?? 0,
                GotTrueDiscipleReward = starResult?.GrantedTrueDiscipleReward == true,
                RemainingEntries = remain,
                ResultSummary = summary
            });

            aux.ActiveTrialId = null;
            aux.CombatLocked = false;
            aux.MatchedTrialId = null;
            aux.EntryConsumed = false;
            KunlunTrialStateHelper.Save(p, aux);
            logger.LogInformation(
                "kunlun-trial settle {WxId} won={Won} stars={Stars} afk={Afk}",
                part.WxId, won, starResult?.StarDelta ?? 0, part.AfkStrikeApplied);
        }
        await scopedDb.SaveChangesAsync();
        combatStore.RemoveCombat(combat.TrialId);
    }

    private static int CountDeaths(KunlunTrialCombatInstance combat, KunlunTrialCombatParticipant self) =>
        combat.Participants.Count(p => p.Side != self.Side && p.Phase == KunlunTrialParticipantPhase.Dead);

    private int DailyLimit()
    {
        var r = config.KunlunTrialRanks;
        return r.DailyAttempts > 0 ? r.DailyAttempts : Rules.DailyLimit;
    }

    private static string BuildSettlementSummary(
        KunlunTrialCombatInstance combat,
        KunlunTrialCombatParticipant part,
        bool won,
        KunlunTrialStarResult? stars,
        string rewardLine,
        int remain)
    {
        var starText = stars is null ? "—" : $"{(stars.StarDelta >= 0 ? "+" : "")}{stars.StarDelta}⭐";
        var rankText = stars is { RankDelta: > 0 } ? $" 升段→{stars.RankName}" : "";
        return $"""
            =====昆仑试炼结果=====
            模式：{combat.Mode}
            胜负：{(won ? "胜" : "负")}
            击杀：{part.PlayerKills}  输出：{part.DamageDealt}
            段位/星星：{starText}{rankText}
            {(string.IsNullOrEmpty(rewardLine) ? "" : rewardLine + "\n")}
            剩余次数：{remain}
            =================
            """;
    }
}
