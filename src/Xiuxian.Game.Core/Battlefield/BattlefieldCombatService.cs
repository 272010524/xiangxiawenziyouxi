using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Battlefield;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Constitution;
using Xiuxian.Game.Core.SpiritualRoot;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Battlefield;

public sealed class BattlefieldCombatService(
    XiuxianDbContext db,
    GameConfigStore config,
    IBattlefieldClock clock,
    BattlefieldMatchStateStore matchStore,
    BattlefieldCombatStateStore combatStore,
    IBattlefieldCombatRandom random,
    BattlefieldReportDispatchService reportDispatch) : IBattlefieldCombatService
{
    private static readonly HashSet<string> AllowedDuringCombat = new(StringComparer.Ordinal)
    {
        "移动战场", "复活", "我方战场", "敌方战场", "战前数据"
    };

    private BattlefieldCombatRulesConfig CombatRules => config.BattlefieldRules.Combat;
    private BattlefieldScheduleConfig Schedule => config.BattlefieldRules.Schedule;

    public Task<bool> IsInBattlefieldCombatAsync(string wxId, CancellationToken cancellationToken = default) =>
        Task.FromResult(combatStore.GetCombatByWxId(wxId) is not null);

    public async Task<bool> IsCombatLockedAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return false;
        return BattlefieldStateHelper.LoadAux(p).CombatLocked;
    }

    public bool IsAllowedCommandDuringCombat(string commandName) =>
        AllowedDuringCombat.Contains(commandName);

    public bool LooksLikeBattlefieldCombatInput(string inputText) =>
        BattlefieldCombatActionParser.TryParse(inputText, out _);

    public (bool Blocked, string Message) TryBlockNonBattlefieldActivity(string wxId)
    {
        var p = db.Players.AsNoTracking().FirstOrDefault(x => x.WxId == wxId);
        if (p is null) return (false, "");
        var aux = BattlefieldStateHelper.LoadAux(p);
        if (aux.CombatLocked)
            return (true, "⚔正在战斗中，无效指令");
        if (BattlefieldStateHelper.IsMatchActive(aux))
            return (true, "❌已匹配战场成功，无法加入其他对战");
        return (false, "");
    }

    public async Task<(bool Ok, string Reply)> MoveBattlefieldAsync(
        string wxId, string? sourceChatId = null, CancellationToken cancellationToken = default)
    {
        await BindBattlefieldChatAsync(wxId, sourceChatId, cancellationToken);
        var combat = combatStore.GetCombatByWxId(wxId);
        if (combat is null) return await TryPreBattleMoveAsync(wxId, cancellationToken);
        var move = HandleCombatMove(wxId, combat);
        if (move.Ok)
            BindParticipantChat(combat, wxId, sourceChatId);
        return move;
    }

    public async Task<(bool Ok, string Reply)> ReviveAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var combat = combatStore.GetCombatByWxId(wxId);
        if (combat is null || combat.Settled) return (false, "❌当前不在征伐战场战斗中");
        var p = GetParticipant(combat, wxId);
        if (p is null) return (false, "❌未找到参战者");
        if (p.Phase == BattlefieldParticipantPhase.Reviving && p.ReviveEndsAt is not null)
        {
            var sec = Math.Max(0, (int)Math.Ceiling((p.ReviveEndsAt.Value - clock.UtcNow).TotalSeconds));
            return (true, $"🕐正在复活中,剩余倒计时:{sec}秒");
        }
        if (p.Phase != BattlefieldParticipantPhase.Dead)
            return p.Phase == BattlefieldParticipantPhase.Alive || p.Phase == BattlefieldParticipantPhase.Moving
                ? (false, "❌你未死亡，无需复活")
                : (false, "❌你已复活，请移动战场");
        var now = clock.UtcNow;
        p.Phase = BattlefieldParticipantPhase.Reviving;
        p.ReviveEndsAt = now.AddSeconds(CombatRules.ReviveDurationSeconds);
        combatStore.SaveCombat(combat);
        return (true, "🆗复活成功,耗时6秒");
    }

    public async Task<(bool Handled, string? Reply)> TryHandleCombatInputAsync(
        string wxId, string inputText, CancellationToken cancellationToken = default)
    {
        var combat = combatStore.GetCombatByWxId(wxId);
        if (combat is null || combat.Settled) return (false, null);
        var self = GetParticipant(combat, wxId);
        if (self is null) return (false, null);
        if (self.Phase == BattlefieldParticipantPhase.AfkControlled)
            return (true, "⚔你已被托管至本场结束");
        if (!BattlefieldCombatActionParser.TryParse(inputText, out var action))
            return (false, null);
        if (self.Phase == BattlefieldParticipantPhase.Dead)
            return (true, "❌你已死亡无法战斗，请先复活");
        if (self.Phase != BattlefieldParticipantPhase.Alive)
            return (false, null);
        return await ExecuteAttackAsync(combat, self, action, cancellationToken);
    }

    public void Tick(DateTimeOffset now)
    {
        TryStartDueCombats(now);
        foreach (var combat in combatStore.GetAllCombats().ToList())
            TickCombat(combat, now);
    }

    private void TryStartDueCombats(DateTimeOffset now)
    {
        foreach (var match in matchStore.GetAllMatches())
        {
            if (now < match.StartUtc) continue;
            var key = $"{match.SlotKey}|{match.TeamA.Id}|{match.TeamB.Id}";
            if (!combatStore.TryMarkMatchCombatStarted(key)) continue;
            if (combatStore.GetAllCombats().Any(c => c.SlotKey == match.SlotKey && !c.Settled &&
                c.Participants.Any(p => match.TeamA.Members.Any(m => m.WxId == p.WxId))))
                continue;
            StartCombatFromMatch(match);
        }
    }

    private void StartCombatFromMatch(BattlefieldMatchInstance match)
    {
        var combatRules = CombatRules;
        var combat = new BattlefieldCombatInstance
        {
            CombatId = $"bf-{match.SlotKey}-{match.TeamA.Id}",
            SlotKey = match.SlotKey,
            StartUtc = match.StartUtc,
            EndUtc = match.StartUtc.AddMinutes(combatRules.MatchDurationMinutes),
            Participants = []
        };
        AddTeam(combat, match.TeamA, "A");
        AddTeam(combat, match.TeamB, "B");
        combatStore.SaveCombat(combat);
    }

    private void AddTeam(BattlefieldCombatInstance combat, BattlefieldTeamState team, string side)
    {
        foreach (var m in team.Members.OrderBy(x => x.Slot))
        {
            var s = m.Snapshot;
            if (s is null) continue;
            combat.Participants.Add(new BattlefieldCombatParticipant
            {
                Key = $"{side}-{m.Slot}",
                Side = side,
                Slot = m.Slot,
                WxId = m.WxId,
                IsAi = m.IsAi,
                DisplayName = s.DisplayName,
                MaxHp = s.Hp,
                Hp = s.Hp,
                Spirit = s.Spirit,
                Soul = s.Soul,
                Attack = Math.Max(1, s.CombatPower / 10),
                CombatPower = s.CombatPower,
                BattlefieldRankId = s.BattlefieldRankId,
                Phase = BattlefieldParticipantPhase.Prepare,
                ChatId = m.Snapshot?.ChatId
            });
        }
    }

    private async Task BindBattlefieldChatAsync(string wxId, string? sourceChatId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(sourceChatId)) return;
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return;
        var aux = BattlefieldStateHelper.LoadAux(p);
        BattlefieldMatchChatBinding.BindAux(aux, sourceChatId);
        BattlefieldStateHelper.SaveAux(p, aux);
        await db.SaveChangesAsync(ct);
    }

    private static void BindParticipantChat(BattlefieldCombatInstance combat, string wxId, string? sourceChatId)
    {
        var part = combat.Participants.FirstOrDefault(x => x.WxId == wxId);
        if (part is null || part.IsAi) return;
        if (!string.IsNullOrWhiteSpace(sourceChatId))
            part.ChatId = sourceChatId;
    }

    private async Task<(bool Ok, string Reply)> TryPreBattleMoveAsync(string wxId, CancellationToken ct)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, BattlefieldTexts.NeedRegister);
        var aux = BattlefieldStateHelper.LoadAux(p);
        if (string.IsNullOrEmpty(aux.QueuedSlotKey)) return (false, "❌请先匹配战场");
        var tz = BattlefieldSchedule.ResolveTimeZone(Schedule);
        var slot = BattlefieldSchedule.FindSlotByKey(aux.QueuedSlotKey, clock.UtcNow, Schedule, tz);
        if (slot is null) return (false, "❌场次无效");
        if (!BattlefieldSchedule.CanMoveBeforeStart(clock.UtcNow, slot))
        {
            var sec = BattlefieldSchedule.SecondsUntilMoveWindow(clock.UtcNow, slot);
            return (false, $"❌战场准备倒计时:{sec}秒");
        }
        var combat = combatStore.GetCombatByWxId(wxId);
        if (combat is not null) return HandleCombatMove(wxId, combat);
        return (false, "❌战斗尚未开始，请等待开战");
    }

    private (bool Ok, string Reply) HandleCombatMove(string wxId, BattlefieldCombatInstance combat)
    {
        if (combat.Settled) return (false, "❌本场战斗已结束");
        var p = GetParticipant(combat, wxId);
        if (p is null) return (false, "❌未找到参战者");
        if (p.Phase == BattlefieldParticipantPhase.Dead)
            return (false, "❌你已死亡无法移动，请先复活");
        if (p.Phase == BattlefieldParticipantPhase.Alive && p.EnteredBattleAt is not null)
            return (false, "❌你已到达战场，请输入指令进入战斗");
        if (p.Phase == BattlefieldParticipantPhase.Moving && p.MoveEndsAt is not null)
        {
            var sec = Math.Max(0, (int)Math.Ceiling((p.MoveEndsAt.Value - clock.UtcNow).TotalSeconds));
            return (true, $"🏃正在移动中,剩余倒计时:{sec}秒");
        }
        if (p.Phase == BattlefieldParticipantPhase.Reviving)
            return (false, "❌请先完成复活");
        var now = clock.UtcNow;
        p.Phase = BattlefieldParticipantPhase.Moving;
        p.MoveEndsAt = now.AddSeconds(CombatRules.MoveDurationSeconds);
        combatStore.SaveCombat(combat);
        _ = DeductWeeklyEntryIfNeededAsync(wxId);
        return (true, "🆗开始往战场移动,耗时6秒");
    }

    private async Task DeductWeeklyEntryIfNeededAsync(string wxId)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId);
        if (p is null) return;
        var aux = BattlefieldStateHelper.LoadAux(p);
        if (aux.EntryConsumed) return;
        BattlefieldStateHelper.EnsureWeeklyEntries(aux, clock.UtcNow, config.BattlefieldRules.WeeklyMatchLimit);
        aux.WeeklyEntriesUsed++;
        aux.EntryConsumed = true;
        aux.CombatLocked = true;
        aux.ActiveCombatId = combatStore.GetCombatByWxId(wxId)?.CombatId;
        BattlefieldStateHelper.SaveAux(p, aux);
        await db.SaveChangesAsync();
    }

    private void TickCombat(BattlefieldCombatInstance combat, DateTimeOffset now)
    {
        if (combat.Settled) return;
        foreach (var p in combat.Participants)
        {
            if (p.Phase == BattlefieldParticipantPhase.Moving && p.MoveEndsAt is not null && now >= p.MoveEndsAt)
                CompleteMove(p, now);
            if (p.Phase == BattlefieldParticipantPhase.Reviving && p.ReviveEndsAt is not null && now >= p.ReviveEndsAt)
                CompleteRevive(p);
        }

        if (combat.Outcome == BattlefieldCombatOutcome.Pending && now >= combat.StartUtc)
            CheckAfkEnter(combat, now);

        foreach (var p in combat.Participants.Where(x => x.Phase == BattlefieldParticipantPhase.AfkControlled))
            TryAiAttack(combat, p, now);

        if (combat.Outcome == BattlefieldCombatOutcome.Pending)
        {
            if (combat.TeamAKills >= CombatRules.WinKillLimit)
                combat.Outcome = BattlefieldCombatOutcome.TeamAWins;
            else if (combat.TeamBKills >= CombatRules.WinKillLimit)
                combat.Outcome = BattlefieldCombatOutcome.TeamBWins;
            else if (now >= combat.EndUtc)
                combat.Outcome = ResolveTimeoutOutcome(combat);
        }

        if (combat.Outcome != BattlefieldCombatOutcome.Pending && !combat.Settled)
            SettleCombatAsync(combat).GetAwaiter().GetResult();
    }

    private void CompleteMove(BattlefieldCombatParticipant p, DateTimeOffset now)
    {
        p.Phase = BattlefieldParticipantPhase.Alive;
        p.EnteredBattleAt = now;
        p.MoveEndsAt = null;
        if (p.PendingReviveInvincibility)
        {
            p.InvincibleUntil = now.AddSeconds(CombatRules.ReviveInvincibleSeconds);
            p.PendingReviveInvincibility = false;
        }
    }

    private void CompleteRevive(BattlefieldCombatParticipant p)
    {
        p.Hp = p.MaxHp;
        p.Spirit = p.MaxHp;
        p.Soul = p.MaxHp / 4;
        p.Phase = BattlefieldParticipantPhase.Prepare;
        p.ReviveEndsAt = null;
        p.InvincibleUntil = null;
        p.PendingReviveInvincibility = true;
    }

    private void CheckAfkEnter(BattlefieldCombatInstance combat, DateTimeOffset now)
    {
        var deadline = combat.StartUtc.AddSeconds(CombatRules.AfkNoEnterSeconds);
        if (now < deadline) return;
        foreach (var p in combat.Participants.Where(x => !x.IsAi && x.EnteredBattleAt is null &&
                     x.Phase is BattlefieldParticipantPhase.Prepare or BattlefieldParticipantPhase.Moving))
            MarkAfk(combat, p, now);
    }

    private void CheckAfkNoAttack(BattlefieldCombatInstance combat, BattlefieldCombatParticipant p, DateTimeOffset now)
    {
        if (p.EnteredBattleAt is null || p.Phase == BattlefieldParticipantPhase.AfkControlled) return;
        var deadline = p.EnteredBattleAt.Value.AddSeconds(CombatRules.AfkNoAttackSeconds);
        if (now < deadline) return;
        if (p.LastEffectiveAttackAt is null || p.LastEffectiveAttackAt < p.EnteredBattleAt)
            MarkAfk(combat, p, now);
    }

    private void MarkAfk(BattlefieldCombatInstance combat, BattlefieldCombatParticipant p, DateTimeOffset now)
    {
        if (p.AfkStrikeApplied) return;
        p.Phase = BattlefieldParticipantPhase.AfkControlled;
        p.AfkStrikeApplied = true;
        _ = DeductWeeklyEntryIfNeededAsync(p.WxId!);
        if (p.LastEffectiveAttackAt is null)
            p.LastEffectiveAttackAt = now;
        combatStore.SaveCombat(combat);
    }

    private void TryAiAttack(BattlefieldCombatInstance combat, BattlefieldCombatParticipant p, DateTimeOffset now)
    {
        if (!CanAttackNow(p, now, basic: true)) return;
        var targets = GetEnemyAlive(combat, p.Side);
        if (targets.Count == 0) return;
        var target = targets[random.Next(0, targets.Count)];
        ApplyHit(combat, p, target, skill: null, now);
    }

    private async Task<(bool Handled, string? Reply)> ExecuteAttackAsync(
        BattlefieldCombatInstance combat,
        BattlefieldCombatParticipant attacker,
        BattlefieldCombatAction action,
        CancellationToken ct)
    {
        var now = clock.UtcNow;
        var isBasic = action.IsBasicAttack;
        if (!CanAttackNow(attacker, now, isBasic))
            return (true, null);

        var targets = GetEnemyAlive(combat, attacker.Side);
        if (targets.Count == 0)
            return (true, "❌无可攻击目标");

        BattlefieldCombatParticipant target;
        if (action.TargetSlot is { } slot)
        {
            target = targets.FirstOrDefault(t => t.Slot == slot)!;
            if (target is null) return (true, "❌指令错误");
        }
        else
            target = targets[random.Next(0, targets.Count)];

        if (target.Hp <= 0) return (true, "❌目标已死亡");

        CombatSkillHit? skill = null;
        double mult = CombatRules.BasicAttackMultiplier;
        PlayerEntity? attackerPlayer = null;
        PlayerEntity? targetPlayer = null;
        if (attacker.WxId is not null)
            attackerPlayer = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == attacker.WxId, ct);
        if (target.WxId is not null)
            targetPlayer = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == target.WxId, ct);

        if (!isBasic && attackerPlayer is not null)
        {
            skill = CombatSkillResolver.Resolve(attackerPlayer, action.SkillCommand!, config);
            mult = config.IsSpiritualRootGameplayActive && skill is not null
                ? skill.Multiplier
                : ResolveSkillMultiplier(skill);
            if (skill is not null)
            {
                var domainActive = attackerPlayer is not null
                    && ConstitutionStateHelper.Load(attackerPlayer).DomainEnabled;
                var (castOk, castErr) = SpiritualCombatResourceGate.ValidateSkillCast(
                    skill, (int)attacker.Spirit, domainActive, config);
                if (!castOk)
                    return (true, castErr);
            }
        }

        attacker.LastGlobalAttackAt = now;
        if (isBasic) attacker.LastBasicAttackAt = now;
        attacker.LastEffectiveAttackAt = now;
        attacker.InvincibleUntil = null;

        var dmg = ComputeDamage(attacker, target, skill, mult, attackerPlayer, targetPlayer);
        ApplyDamage(combat, attacker, target, dmg, now);
        if (skill is not null && config.IsSpiritualRootGameplayActive && skill.SpiritCost > 0)
        {
            var spirit = (int)attacker.Spirit;
            SpiritualCombatResourceGate.ConsumeSpirit(ref spirit, skill);
            attacker.Spirit = spirit;
        }
        CheckAfkNoAttack(combat, attacker, now);
        combatStore.SaveCombat(combat);
        if (combat.Outcome != BattlefieldCombatOutcome.Pending)
            await SettleCombatAsync(combat);
        return (true, null);
    }

    private bool CanAttackNow(BattlefieldCombatParticipant p, DateTimeOffset now, bool basic)
    {
        if (p.LastGlobalAttackAt is not null &&
            (now - p.LastGlobalAttackAt.Value).TotalSeconds < CombatRules.GlobalAttackIntervalSeconds)
            return false;
        if (basic && p.LastBasicAttackAt is not null &&
            (now - p.LastBasicAttackAt.Value).TotalSeconds < CombatRules.BasicAttackCooldownSeconds)
            return false;
        return true;
    }

    private long ComputeDamage(
        BattlefieldCombatParticipant attacker,
        BattlefieldCombatParticipant target,
        CombatSkillHit? skill,
        double mult,
        PlayerEntity? attackerPlayer,
        PlayerEntity? targetPlayer)
    {
        if (target.InvincibleUntil is not null && clock.UtcNow < target.InvincibleUntil)
            return 0;
        var profile = CombatEngagementProfile.For(CombatMode.Arena);
        SpiritualCombatContext? spiritual = null;
        if (config.IsSpiritualRootGameplayActive && attackerPlayer is not null)
        {
            var domainActive = ConstitutionStateHelper.Load(attackerPlayer).DomainEnabled;
            var domainMult = domainActive
                ? ConstitutionStateHelper.GetCombatPowerMultiplier(attackerPlayer, config)
                : 1.0;
            spiritual = new SpiritualCombatContext(
                SpiritualCombatRootIds.Resolve(attackerPlayer),
                targetPlayer is not null ? SpiritualCombatRootIds.Resolve(targetPlayer) : null,
                domainMult);
            mult = skill is null ? 1.0 : skill.Multiplier;
        }

        var turn = CombatTurnResolver.Resolve(
            attacker.Attack, target.Attack, skill, profile, config, spiritual);
        return Math.Max(1, (long)(turn.DamageDealt * (spiritual is null ? mult : 1.0)));
    }

    private void ApplyHit(
        BattlefieldCombatInstance combat,
        BattlefieldCombatParticipant attacker,
        BattlefieldCombatParticipant target,
        CombatSkillHit? skill,
        DateTimeOffset now)
    {
        var mult = skill is null ? CombatRules.BasicAttackMultiplier : ResolveSkillMultiplier(skill);
        attacker.LastGlobalAttackAt = now;
        if (skill is null) attacker.LastBasicAttackAt = now;
        attacker.LastEffectiveAttackAt = now;
        var dmg = ComputeDamage(attacker, target, skill, mult, attackerPlayer: null, targetPlayer: null);
        ApplyDamage(combat, attacker, target, dmg, now);
        combatStore.SaveCombat(combat);
    }

    private void ApplyDamage(
        BattlefieldCombatInstance combat,
        BattlefieldCombatParticipant attacker,
        BattlefieldCombatParticipant target,
        long dmg,
        DateTimeOffset now)
    {
        if (dmg <= 0) return;
        target.Hp = Math.Max(0, target.Hp - dmg);
        attacker.DamageDealt += dmg;
        target.DamageTaken += dmg;
        if (target.Hp <= 0)
        {
            target.Phase = BattlefieldParticipantPhase.Dead;
            attacker.PlayerKills++;
            if (attacker.Side == "A") combat.TeamAKills++;
            else combat.TeamBKills++;
        }
    }

    private double ResolveSkillMultiplier(CombatSkillHit? skill)
    {
        if (skill is null) return CombatRules.BasicAttackMultiplier;
        if (CombatRules.SkillMultiplierTypes.TryGetValue(skill.Key, out var type))
            return type switch
            {
                "elementalRootSkill1" => CombatRules.ElementalRootSkill1Multiplier,
                "mutatedRootSkill1" => CombatRules.MutatedRootSkill1Multiplier,
                "skill2" => CombatRules.Skill2Multiplier,
                "midDivineSkill" => CombatRules.MidDivineSkillMultiplier,
                "highDivineSkill" => CombatRules.HighDivineSkillMultiplier,
                _ => 1.0
            };
        return skill.Multiplier;
    }

    private static List<BattlefieldCombatParticipant> GetEnemyAlive(BattlefieldCombatInstance combat, string side)
    {
        var enemy = side == "A" ? "B" : "A";
        return combat.Participants
            .Where(p => p.Side == enemy && p.Hp > 0 &&
                        p.Phase is not BattlefieldParticipantPhase.Dead and
                        not BattlefieldParticipantPhase.Settled and
                        not BattlefieldParticipantPhase.Finished)
            .ToList();
    }

    private BattlefieldCombatOutcome ResolveTimeoutOutcome(BattlefieldCombatInstance combat)
    {
        if (combat.TeamAKills > combat.TeamBKills) return BattlefieldCombatOutcome.TeamAWins;
        if (combat.TeamBKills > combat.TeamAKills) return BattlefieldCombatOutcome.TeamBWins;
        var aDmg = combat.Participants.Where(p => p.Side == "A").Sum(p => p.DamageDealt);
        var bDmg = combat.Participants.Where(p => p.Side == "B").Sum(p => p.DamageDealt);
        if (aDmg > bDmg) return BattlefieldCombatOutcome.TeamAWins;
        if (bDmg > aDmg) return BattlefieldCombatOutcome.TeamBWins;
        var aPow = combat.Participants.Where(p => p.Side == "A").Sum(p => p.CombatPower);
        var bPow = combat.Participants.Where(p => p.Side == "B").Sum(p => p.CombatPower);
        return aPow >= bPow ? BattlefieldCombatOutcome.TeamAWins : BattlefieldCombatOutcome.TeamBWins;
    }

    private async Task SettleCombatAsync(BattlefieldCombatInstance combat)
    {
        if (combat.Settled) return;
        combat.Settled = true;
        var winSide = combat.Outcome == BattlefieldCombatOutcome.TeamAWins ? "A" : "B";
        var lines = new List<BattlefieldCombatSettlementLine>();

        foreach (var part in combat.Participants.Where(p => !p.IsAi && p.WxId is not null))
        {
            var player = await db.Players.FirstOrDefaultAsync(x => x.WxId == part.WxId);
            if (player is null) continue;
            var won = part.Side == winSide;
            var aux = BattlefieldStateHelper.LoadAux(player);
            var line = BuildSettlementLine(combat, part, player, aux, won, winSide);
            ApplySettlement(player, aux, line, won);
            lines.Add(line);
            combat.PendingReports[part.WxId!] = line.ReportText;
        }

        foreach (var part in combat.Participants)
            part.Phase = BattlefieldParticipantPhase.Settled;

        combatStore.SaveCombat(combat);
        await db.SaveChangesAsync();
        var dispatchEntries = combat.Participants
            .Where(p => !p.IsAi && p.WxId is not null && combat.PendingReports.ContainsKey(p.WxId))
            .Select(p => (p.WxId!, p.ChatId, combat.PendingReports[p.WxId!]))
            .ToList();
        reportDispatch.EnqueueFromSettlement(dispatchEntries);
        try
        {
            await reportDispatch.ProcessPendingAsync(CancellationToken.None);
        }
        catch
        {
            // 结算已完成；投递失败由重试队列处理
        }
        ClearMatchRefs(combat);
        combatStore.RemoveCombat(combat.CombatId);
    }

    private BattlefieldCombatSettlementLine BuildSettlementLine(
        BattlefieldCombatInstance combat,
        BattlefieldCombatParticipant part,
        PlayerEntity player,
        BattlefieldAuxState aux,
        bool won,
        string winSide)
    {
        var team = combat.Participants.Where(p => p.Side == part.Side).ToList();
        var teamDmg = Math.Max(1, team.Sum(p => p.DamageDealt));
        var teamTaken = Math.Max(1, team.Sum(p => p.DamageTaken));
        var killMerit = part.PlayerKills * CombatRules.KillMerit;
        var baseMerit = won
            ? BattlefieldRankProgression.ComputeWinBaseMerit(player.BattlefieldRankId, CombatRules)
            : CombatRules.FailureBaseMerit;
        var afkPenalty = 0;
        if (part.AfkStrikeApplied)
        {
            aux.AfkCount++;
            var pen = config.BattlefieldRules.Afk.Penalties
                .FirstOrDefault(p => p.StrikeCount == Math.Min(aux.AfkCount, 2));
            afkPenalty = pen?.ExtraMeritPenalty is > 0 ? -pen.ExtraMeritPenalty : 0;
            if (pen?.BanDays > 0)
                aux.BannedUntil = clock.UtcNow.AddDays(pen.BanDays);
        }

        var meritTotal = baseMerit + killMerit + afkPenalty;
        var starsApplied = 0;
        if (won)
        {
            var planned = 1;
            if (IsTeamMvp(combat, part, winSide, won: true))
            {
                aux.WinMvpCount++;
                if (aux.WinMvpCount >= CombatRules.MvpStreakRequired)
                {
                    planned++;
                    aux.WinMvpCount = 0;
                }
            }
            if (IsTopMvp(combat, part, winSide))
                planned++;
            planned = Math.Min(planned, CombatRules.MaxStarsGainPerBattle);
            starsApplied = BattlefieldRankProgression.ApplyStarDelta(
                player, config.BattlefieldRanks.Ranks, planned, CombatRules.MaxStarsGainPerBattle);
        }
        else
        {
            var rank = config.BattlefieldRanks.Ranks.FirstOrDefault(r => r.Id == player.BattlefieldRankId);
            var deduct = BattlefieldRankProgression.CanLoseStars(player, rank) ? -1 : 0;
            if (IsTeamMvp(combat, part, winSide, won: false))
            {
                aux.LoseMvpCount++;
                if (aux.LoseMvpCount >= CombatRules.MvpStreakRequired)
                {
                    deduct = 0;
                    aux.LoseMvpCount = 0;
                }
            }
            if (deduct < 0)
                starsApplied = BattlefieldRankProgression.ApplyStarDelta(player, config.BattlefieldRanks.Ranks, deduct, 1);
        }

        if (won)
        {
            aux.WinStreak++;
            aux.LoseStreak = 0;
        }
        else
        {
            aux.LoseStreak++;
            aux.WinStreak = 0;
        }

        var line = new BattlefieldCombatSettlementLine
        {
            WxId = part.WxId!,
            Won = won,
            MeritBase = baseMerit,
            MeritKills = killMerit,
            MeritAfkPenalty = afkPenalty,
            MeritTotal = meritTotal,
            StarsDelta = starsApplied,
            IsWinMvp = won && IsTeamMvp(combat, part, winSide, true),
            IsLoseMvp = !won && IsTeamMvp(combat, part, winSide, false),
            IsTopMvp = won && IsTopMvp(combat, part, winSide),
            OutputShare = part.DamageDealt / (double)teamDmg,
            TankShare = part.DamageTaken / (double)teamTaken,
            WasAfk = part.AfkStrikeApplied
        };
        line.ReportText = BattlefieldCombatReportBuilder.Build(line, won ? "【征伐战场·胜】" : "【征伐战场·负】");
        return line;
    }

    private void ApplySettlement(PlayerEntity player, BattlefieldAuxState aux, BattlefieldCombatSettlementLine line, bool won)
    {
        if (line.MeritTotal != 0)
        {
            player.BattlefieldMerit += line.MeritTotal;
            player.SeasonBattlefieldMerit += line.MeritTotal;
        }
        var mvpTag = line.IsTopMvp ? "顶级MVP" :
            line.IsWinMvp ? "胜方MVP" :
            line.IsLoseMvp ? "败方MVP" : "";
        var afkTag = line.WasAfk ? "挂机" : "";
        aux.Records.Insert(0, new BattlefieldRecordEntry
        {
            At = clock.UtcNow,
            Summary =
                $"{(line.Won ? "胜" : "负")} 积分{line.MeritTotal:+0;-#} 击败{line.MeritKills} 击杀{line.MeritKills / CombatRules.KillMerit} " +
                $"输出{line.OutputShare:P0} 承伤{line.TankShare:P0}{mvpTag}{afkTag}"
        });
        if (aux.Records.Count > 20) aux.Records.RemoveAt(aux.Records.Count - 1);
        aux.QueuedSlotKey = null;
        aux.TeamId = null;
        aux.TeamSlot = 0;
        aux.ActiveCombatId = null;
        aux.CombatLocked = false;
        aux.EntryConsumed = false;
        BattlefieldStateHelper.SaveAux(player, aux);
    }

    private static bool IsTeamMvp(BattlefieldCombatInstance combat, BattlefieldCombatParticipant part, string winSide, bool won)
    {
        var side = won ? winSide : (winSide == "A" ? "B" : "A");
        var team = combat.Participants.Where(p => p.Side == side).ToList();
        var max = team.Max(p => p.DamageDealt);
        return part.DamageDealt > 0 && part.DamageDealt >= max;
    }

    private bool IsTopMvp(BattlefieldCombatInstance combat, BattlefieldCombatParticipant part, string winSide)
    {
        if (part.Side != winSide) return false;
        var team = combat.Participants.Where(p => p.Side == winSide).ToList();
        var total = team.Sum(p => p.DamageDealt);
        return total > 0 && part.DamageDealt / (double)total >= CombatRules.TopMvpDamageShare;
    }

    private void ClearMatchRefs(BattlefieldCombatInstance combat)
    {
        foreach (var wx in combat.Participants.Where(p => p.WxId is not null).Select(p => p.WxId!))
        {
            var p = db.Players.FirstOrDefault(x => x.WxId == wx);
            if (p is null) continue;
            var aux = BattlefieldStateHelper.LoadAux(p);
            aux.QueuedSlotKey = null;
            aux.TeamId = null;
            aux.CombatLocked = false;
            aux.ActiveCombatId = null;
            aux.BattlefieldChatId = null;
            BattlefieldStateHelper.SaveAux(p, aux);
        }
    }

    private static BattlefieldCombatParticipant? GetParticipant(BattlefieldCombatInstance combat, string wxId) =>
        combat.Participants.FirstOrDefault(p => p.WxId == wxId);

    public Task SettleCombatForTestsAsync(BattlefieldCombatInstance combat) => SettleCombatAsync(combat);
}
