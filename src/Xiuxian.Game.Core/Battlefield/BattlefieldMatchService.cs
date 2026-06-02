using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Battlefield;
using Xiuxian.Game.Abstractions.Combat;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Gm;
using Xiuxian.Game.Core.Kunlun.Trial;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Battlefield;

public sealed class BattlefieldMatchService(
    XiuxianDbContext db,
    GameConfigStore config,
    IBattlefieldClock clock,
    BattlefieldMatchStateStore store,
    BattlefieldAiPlayerFactory aiFactory,
    IRealtimeCombatService combat,
    KunlunTrialCombatStore kunlunTrialCombatStore) : IBattlefieldMatchService, IBattlefieldActivityGuard
{
    private BattlefieldScheduleConfig Schedule => config.BattlefieldRules.Schedule;
    private TimeZoneInfo Tz => BattlefieldSchedule.ResolveTimeZone(Schedule);

    public async Task<(bool Ok, string Reply)> StartMatchAsync(
        string wxId, string? sourceChatId = null, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, BattlefieldTexts.NeedRegister);
        var aux = BattlefieldStateHelper.LoadAux(p);
        if (IsBanned(aux)) return (false, "❌匹配失败，你已被禁赛");
        BattlefieldStateHelper.EnsureWeeklyEntries(aux, clock.UtcNow, config.BattlefieldRules.WeeklyMatchLimit);
        var unlimitedBattlefield = GmOpsService.HasUnlimitedRun(p, GmOpsConstants.RunBattlefield);
        if (!unlimitedBattlefield &&
            BattlefieldStateHelper.WeeklyRemaining(aux, config.BattlefieldRules.WeeklyMatchLimit) + GmOpsService.GetRunBonus(p, GmOpsConstants.RunBattlefield) <= 0)
            return (false, "❌匹配失败，当前已无战场次数");
        if (await IsInOtherCombatAsync(wxId, cancellationToken))
            return (false, "❌匹配失败，当前已加入其他对战");
        var trialBlock = await KunlunTrialActivityGuard.CheckCanStartBattlefieldAsync(
            db, kunlunTrialCombatStore, wxId, cancellationToken);
        if (trialBlock.Blocked) return (false, trialBlock.Message);
        if (BattlefieldStateHelper.IsMatchActive(aux))
            return (false, "❌匹配失败，当前已在匹配队列或队伍中");
        var bypassSchedule = GmOpsService.CanBypassBattlefieldSchedule(p);
        var slot = bypassSchedule
            ? ResolveGmTestSlot(clock.UtcNow)
            : BattlefieldSchedule.ResolveRegistrationSlot(clock.UtcNow, Schedule, Tz);
        if (slot is null) return (false, "❌匹配失败，当前不在战场开放时间");

        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        if (snap.CombatPower < config.BattlefieldRules.EntryMinCombatPower)
            return (false, $"❌匹配失败，战力需≥{config.BattlefieldRules.EntryMinCombatPower}");

        aux.QueuedSlotKey = slot.SlotKey;
        aux.TeamId = null;
        aux.TeamSlot = 0;
        BattlefieldMatchChatBinding.BindAux(aux, sourceChatId);
        BattlefieldStateHelper.SaveAux(p, aux);
        var boundChat = BattlefieldMatchChatBinding.ResolveChatId(aux, sourceChatId);
        store.Enqueue(slot.SlotKey, new BattlefieldQueueEntry
        {
            WxId = wxId,
            CombatPower = snap.CombatPower,
            BattlefieldRankId = p.BattlefieldRankId,
            WinStreak = aux.WinStreak,
            LoseStreak = aux.LoseStreak,
            QueuedAt = clock.UtcNow,
            ChatId = boundChat
        });
        await SaveAsync(p, cancellationToken);
        var timeLabel = BattlefieldSchedule.FormatLocalTime(slot.StartUtc, Tz);
        var autoMin = Schedule.AutoEnterBeforeStartMinutes;
        return (true, $"""
            🆗成功匹配{timeLabel}战场,匹配成功后提前{autoMin}分钟自动进入战场并进入准备阶段
            🆗匹配期间不能参与其他活动【取消匹配战场】退出匹配队列
            """);
    }

    public async Task<(bool Ok, string Reply)> CancelMatchAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, BattlefieldTexts.NeedRegister);
        var aux = BattlefieldStateHelper.LoadAux(p);
        if (string.IsNullOrEmpty(aux.QueuedSlotKey))
            return (false, "❌当前未在匹配队列");
        var slot = BattlefieldSchedule.FindSlotByKey(aux.QueuedSlotKey, clock.UtcNow, Schedule, Tz);
        if (slot is not null && !BattlefieldSchedule.CanCancelMatch(clock.UtcNow, slot))
            return (false, "❌无法取消匹配，战斗即将开始");
        var slotKey = aux.QueuedSlotKey;
        store.Dequeue(slotKey, wxId);
        await CancelMatchClearTeamAsync(p, aux, cancellationToken);
        aux.QueuedSlotKey = null;
        aux.CombatLocked = false;
        BattlefieldStateHelper.SaveAux(p, aux);
        await SaveAsync(p, cancellationToken);
        return (true, "✅已取消战场匹配，自动解散/退出战场队伍");
    }

    public async Task<(bool Ok, string Reply)> CreateTeamAsync(
        string wxId, string? sourceChatId = null, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, BattlefieldTexts.NeedRegister);
        var aux = BattlefieldStateHelper.LoadAux(p);
        if (!string.IsNullOrEmpty(aux.TeamId))
            return (false, "❌创建队伍失败，你已加入其他队伍");
        if (string.IsNullOrEmpty(aux.QueuedSlotKey))
            return (false, "❌创建队伍失败，请先匹配战场");
        var slot = BattlefieldSchedule.FindSlotByKey(aux.QueuedSlotKey, clock.UtcNow, Schedule, Tz);
        if (slot is not null && BattlefieldSchedule.IsLocked(clock.UtcNow, slot))
            return (false, "❌无法解散，战斗即将开始，挂机有封号风险");

        BattlefieldMatchChatBinding.BindAux(aux, sourceChatId);
        var teamId = Guid.NewGuid().ToString("N")[..12];
        var snap = ToParticipant(p, 1, true, BattlefieldMatchChatBinding.ResolveChatId(aux, sourceChatId));
        var team = new BattlefieldTeamState
        {
            Id = teamId,
            LeaderWxId = wxId,
            SlotKey = aux.QueuedSlotKey,
            Members = [new BattlefieldTeamMember { Slot = 1, WxId = wxId, Snapshot = snap }]
        };
        store.SaveTeam(team);
        aux.TeamId = teamId;
        aux.TeamSlot = 1;
        BattlefieldStateHelper.SaveAux(p, aux);
        await SaveAsync(p, cancellationToken);
        var max = config.BattlefieldRules.TeamMaxSize;
        return (true, $"""
            🆗创建成功,队伍最大数量{max}人
            【@XXX 邀请战场组队】邀请玩家加入队伍
            """);
    }

    public async Task<(bool Ok, string Reply)> InviteAsync(string inviterWxId, string targetWxId, CancellationToken cancellationToken = default)
    {
        var inviter = await RequirePlayerAsync(inviterWxId, cancellationToken);
        if (inviter is null) return (false, BattlefieldTexts.NeedRegister);
        var invAux = BattlefieldStateHelper.LoadAux(inviter);
        if (string.IsNullOrEmpty(invAux.TeamId))
            return (false, "❌请先创建战场队伍");
        var team = store.GetTeam(invAux.TeamId);
        if (team is null) return (false, "❌队伍不存在");
        if (team.LeaderWxId != inviterWxId) return (false, "❌仅队长可邀请");
        if (team.Members.Count >= config.BattlefieldRules.TeamMaxSize)
            return (false, "❌队伍已满");
        var slot = BattlefieldSchedule.FindSlotByKey(team.SlotKey, clock.UtcNow, Schedule, Tz);
        if (slot is not null && BattlefieldSchedule.IsLocked(clock.UtcNow, slot))
            return (false, "❌无法邀请，战斗即将开始");

        var target = await db.Players.FirstOrDefaultAsync(x => x.WxId == targetWxId, cancellationToken);
        if (target is null) return (false, "❌邀请失败，对方不存在");
        var tAux = BattlefieldStateHelper.LoadAux(target);
        if (!string.IsNullOrEmpty(tAux.TeamId))
            return (false, "❌邀请失败，对方已加入其他队伍");
        if (string.IsNullOrEmpty(tAux.QueuedSlotKey) || tAux.QueuedSlotKey != team.SlotKey)
            return (false, "❌邀请失败，对方未匹配");
        if (IsBanned(tAux)) return (false, "❌邀请失败，对方已被禁赛");
        BattlefieldStateHelper.EnsureWeeklyEntries(tAux, clock.UtcNow, config.BattlefieldRules.WeeklyMatchLimit);
        if (BattlefieldStateHelper.WeeklyRemaining(tAux, config.BattlefieldRules.WeeklyMatchLimit) <= 0)
            return (false, "❌邀请失败，对方已没有战场次数");

        tAux.PendingInviteTeamId = team.Id;
        BattlefieldStateHelper.SaveAux(target, tAux);
        await db.SaveChangesAsync(cancellationToken);
        var name = target.NickName ?? target.WxId;
        return (true, $"""
            👬成功邀请【{name}】加入战场队伍
            🧑‍🤝‍🧑让对方发送【同意战场】即可加入你的队伍
            """);
    }

    public async Task<(bool Ok, string Reply)> AcceptTeamAsync(
        string wxId, string? sourceChatId = null, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, BattlefieldTexts.NeedRegister);
        var aux = BattlefieldStateHelper.LoadAux(p);
        if (string.IsNullOrEmpty(aux.PendingInviteTeamId))
            return (false, "❌暂无待同意的战场邀请");
        var team = store.GetTeam(aux.PendingInviteTeamId);
        if (team is null) return (false, "❌队伍已解散");
        if (team.Members.Count >= config.BattlefieldRules.TeamMaxSize)
            return (false, "❌队伍已满");
        var slot = BattlefieldSchedule.FindSlotByKey(team.SlotKey, clock.UtcNow, Schedule, Tz);
        if (slot is not null && BattlefieldSchedule.IsLocked(clock.UtcNow, slot))
            return (false, "❌无法加入，战斗即将开始");

        if (!string.IsNullOrEmpty(aux.TeamId) && aux.TeamId != team.Id)
            return (false, "❌你已加入其他队伍");
        if (string.IsNullOrEmpty(aux.QueuedSlotKey) || aux.QueuedSlotKey != team.SlotKey)
            return (false, "❌请先匹配同场次战场");

        BattlefieldMatchChatBinding.BindAux(aux, sourceChatId);
        var nextSlot = team.Members.Count + 1;
        team.Members.Add(new BattlefieldTeamMember
        {
            Slot = nextSlot,
            WxId = wxId,
            Snapshot = ToParticipant(p, nextSlot, false, BattlefieldMatchChatBinding.ResolveChatId(aux, sourceChatId))
        });
        store.SaveTeam(team);
        aux.TeamId = team.Id;
        aux.TeamSlot = nextSlot;
        aux.PendingInviteTeamId = null;
        BattlefieldStateHelper.SaveAux(p, aux);
        await SaveAsync(p, cancellationToken);
        return (true, """
            🚙已成功组队,等待开战
            👥【战场队伍】查看当前队伍
            """);
    }

    public async Task<string> ShowTeamAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return BattlefieldTexts.NeedRegister;
        var aux = BattlefieldStateHelper.LoadAux(p);
        if (string.IsNullOrEmpty(aux.TeamId)) return "当前未加入战场队伍。";
        var team = store.GetTeam(aux.TeamId);
        if (team is null) return "队伍已解散。";
        var lines = team.Members.OrderBy(m => m.Slot).Select(FormatMemberLine);
        return "=====战场队伍=====\n" + string.Join("\n", lines);
    }

    public async Task<(bool Ok, string Reply)> DisbandTeamAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, BattlefieldTexts.NeedRegister);
        var aux = BattlefieldStateHelper.LoadAux(p);
        if (string.IsNullOrEmpty(aux.TeamId)) return (false, "❌当前无队伍");
        var team = store.GetTeam(aux.TeamId);
        if (team is null) { ClearTeamRef(aux); await SaveAsync(p, cancellationToken); return (true, "✅队伍已解散"); }
        if (team.LeaderWxId != wxId) return (false, "❌仅队长可解散队伍");
        var slot = BattlefieldSchedule.FindSlotByKey(team.SlotKey, clock.UtcNow, Schedule, Tz);
        if (slot is not null && !BattlefieldSchedule.CanCancelMatch(clock.UtcNow, slot))
            return (false, "❌无法解散，战斗即将开始，挂机有封号风险");
        await ClearTeamMembersAsync(team, cancellationToken);
        store.RemoveTeam(team.Id);
        return (true, "✅战场队伍已解散");
    }

    public async Task<(bool Ok, string Reply)> LeaveTeamAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(wxId, cancellationToken);
        if (p is null) return (false, BattlefieldTexts.NeedRegister);
        var aux = BattlefieldStateHelper.LoadAux(p);
        if (string.IsNullOrEmpty(aux.TeamId)) return (false, "❌当前无队伍");
        var team = store.GetTeam(aux.TeamId);
        if (team is null) { ClearTeamRef(aux); await SaveAsync(p, cancellationToken); return (true, "✅已退出队伍"); }
        if (team.LeaderWxId == wxId) return (false, "❌退出失败，队长发送解散战场队伍");
        var slot = BattlefieldSchedule.FindSlotByKey(team.SlotKey, clock.UtcNow, Schedule, Tz);
        if (slot is not null && !BattlefieldSchedule.CanCancelMatch(clock.UtcNow, slot))
            return (false, "❌无法退出战场队伍，战斗即将开始");
        team.Members.RemoveAll(m => m.WxId == wxId);
        store.SaveTeam(team);
        ClearTeamRef(aux);
        await SaveAsync(p, cancellationToken);
        return (true, "✅已退出战场队伍");
    }

    public async Task<(bool Ok, string Reply)> KickMemberAsync(string leaderWxId, int slotIndex, CancellationToken cancellationToken = default)
    {
        var p = await RequirePlayerAsync(leaderWxId, cancellationToken);
        if (p is null) return (false, BattlefieldTexts.NeedRegister);
        var aux = BattlefieldStateHelper.LoadAux(p);
        if (string.IsNullOrEmpty(aux.TeamId)) return (false, "❌当前无队伍");
        var team = store.GetTeam(aux.TeamId);
        if (team is null) return (false, "❌队伍不存在");
        if (team.LeaderWxId != leaderWxId) return (false, "❌仅队长可踢人");
        var slot = BattlefieldSchedule.FindSlotByKey(team.SlotKey, clock.UtcNow, Schedule, Tz);
        if (slot is not null && !BattlefieldSchedule.CanCancelMatch(clock.UtcNow, slot))
            return (false, "❌无法踢出，战斗即将开始");
        var member = team.Members.FirstOrDefault(m => m.Slot == slotIndex);
        if (member is null || member.WxId is null) return (false, "❌队员不存在");
        if (member.WxId == leaderWxId) return (false, "❌不能踢出自己");
        team.Members.Remove(member);
        store.SaveTeam(team);
        var kicked = await db.Players.FirstOrDefaultAsync(x => x.WxId == member.WxId, cancellationToken);
        if (kicked is not null)
        {
            var kAux = BattlefieldStateHelper.LoadAux(kicked);
            ClearTeamRef(kAux);
            BattlefieldStateHelper.SaveAux(kicked, kAux);
            await db.SaveChangesAsync(cancellationToken);
        }
        return (true, "✅已踢出队员");
    }

    public Task<string> ShowFriendlyTeamAsync(string wxId, CancellationToken cancellationToken = default) =>
        ShowSideAsync(wxId, own: true, cancellationToken);

    public Task<string> ShowEnemyTeamAsync(string wxId, CancellationToken cancellationToken = default) =>
        ShowSideAsync(wxId, own: false, cancellationToken);

    public async Task<string> ShowPreBattleDataAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var own = await ShowFriendlyTeamAsync(wxId, cancellationToken);
        var enemy = await ShowEnemyTeamAsync(wxId, cancellationToken);
        return $"=====战前数据=====\n{own}\n\n{enemy}";
    }

    public (bool Blocked, string Message) TryBlockCombatActivity(string wxId)
    {
        var p = db.Players.AsNoTracking().FirstOrDefault(x => x.WxId == wxId);
        if (p is null) return (false, "");
        var aux = BattlefieldStateHelper.LoadAux(p);
        if (!BattlefieldStateHelper.IsMatchActive(aux)) return (false, "");
        return (true, "❌已匹配战场成功，无法加入其他对战");
    }

    private async Task<string> ShowSideAsync(string wxId, bool own, CancellationToken cancellationToken)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return BattlefieldTexts.NeedRegister;
        var aux = BattlefieldStateHelper.LoadAux(p);
        if (string.IsNullOrEmpty(aux.QueuedSlotKey))
            return "❌请先匹配战场";
        var slot = BattlefieldSchedule.FindSlotByKey(aux.QueuedSlotKey, clock.UtcNow, Schedule, Tz);
        if (slot is null) return "❌场次无效";
        if (own && !BattlefieldSchedule.CanViewOwnTeam(clock.UtcNow, slot))
            return "❌赛前3分钟方可查看我方战场";
        if (!own && !BattlefieldSchedule.CanViewEnemyTeam(clock.UtcNow, slot))
            return "❌赛前2分钟方可查看敌方战场";

        var match = store.GetMatch(aux.QueuedSlotKey);
        if (match is null) return own ? "⏳我方阵容准备中…" : "⏳敌方阵容准备中…";
        var mySide = ResolvePlayerSide(match, wxId);
        if (mySide is null) return "❌未找到你的阵容";
        var team = own ? mySide : (mySide == match.TeamA ? match.TeamB : match.TeamA);
        var title = own ? "我方战场" : "敌方战场";
        var lines = team.Members.OrderBy(m => m.Slot).Select(FormatMemberLine);
        return $"====={title}=====\n" + string.Join("\n", lines);
    }

    public void ProcessSlotLock(string slotKey)
    {
        if (!store.TryMarkLockProcessed(slotKey)) return;
        var slot = BattlefieldSchedule.FindSlotByKey(slotKey, clock.UtcNow, Schedule, Tz);
        if (slot is null) return;

        var teams = BuildTeamsForSlot(slotKey);
        var match = new BattlefieldMatchInstance
        {
            SlotKey = slotKey,
            StartUtc = slot.StartUtc,
            Locked = true,
            AiFilled = true
        };

        if (teams.Count >= 2)
        {
            match.TeamA = teams[0];
            match.TeamB = teams[1];
            for (var i = 2; i < teams.Count; i += 2)
            {
                if (i + 1 < teams.Count)
                    store.SaveMatch(CloneMatch(slotKey, teams[i], teams[i + 1], slot.StartUtc));
            }
        }
        else if (teams.Count == 1)
        {
            match.TeamA = teams[0];
            match.TeamB = CreateAiEnemyTeam(teams[0], slotKey);
        }
        else
        {
            var solo = store.GetQueue(slotKey).OrderByDescending(q => q.CombatPower).FirstOrDefault();
            if (solo is null) return;
            match.TeamA = CreateSoloTeam(solo, slotKey);
            match.TeamB = CreateAiEnemyTeam(match.TeamA, slotKey);
        }

        match.TeamA.Locked = match.TeamB.Locked = true;
        match.TeamA.Side = "A";
        match.TeamB.Side = "B";
        RefreshMemberChatIds(match.TeamA);
        RefreshMemberChatIds(match.TeamB);
        store.SaveMatch(match);
    }

    private void RefreshMemberChatIds(BattlefieldTeamState team)
    {
        foreach (var m in team.Members.Where(x => x.WxId is not null))
        {
            var p = db.Players.AsNoTracking().FirstOrDefault(x => x.WxId == m.WxId);
            if (p is null) continue;
            var aux = BattlefieldStateHelper.LoadAux(p);
            var chat = BattlefieldMatchChatBinding.ResolveChatId(aux, m.Snapshot?.ChatId);
            if (m.Snapshot is null) continue;
            if (!string.IsNullOrEmpty(chat))
                m.Snapshot.ChatId = chat;
        }
    }

    private List<BattlefieldTeamState> BuildTeamsForSlot(string slotKey)
    {
        var result = new List<BattlefieldTeamState>();
        var max = config.BattlefieldRules.TeamMaxSize;
        var queued = store.GetQueue(slotKey).ToList();
        var inTeamWx = new HashSet<string>(StringComparer.Ordinal);
        var manualTeams = store.GetTeamsForSlot(slotKey).ToList();

        foreach (var team in manualTeams)
        {
            FillAi(team);
            result.Add(team);
            foreach (var m in team.Members.Where(x => x.WxId is not null))
                inTeamWx.Add(m.WxId!);
        }

        var solos = queued.Where(q => !inTeamWx.Contains(q.WxId)).OrderBy(q => q.CombatPower).ToList();
        while (solos.Count > 0)
        {
            var chunk = solos.Take(max).ToList();
            solos = solos.Skip(chunk.Count).ToList();
            var team = new BattlefieldTeamState
            {
                Id = Guid.NewGuid().ToString("N")[..12],
                LeaderWxId = chunk[0].WxId,
                SlotKey = slotKey,
                Members = []
            };
            var slotNum = 1;
            foreach (var q in chunk)
            {
                var p = db.Players.AsNoTracking().First(x => x.WxId == q.WxId);
                team.Members.Add(new BattlefieldTeamMember
                {
                    Slot = slotNum++,
                    WxId = q.WxId,
                    Snapshot = ToParticipant(p, slotNum - 1, slotNum == 1, q.ChatId)
                });
            }
            FillAi(team);
            result.Add(team);
        }

        return result;
    }

    private void FillAi(BattlefieldTeamState team)
    {
        if (!config.BattlefieldRules.Ai.Enabled) return;
        var max = config.BattlefieldRules.TeamMaxSize;
        var need = max - team.Members.Count;
        if (need <= 0) return;
        var anchor = team.Members.FirstOrDefault()?.Snapshot?.CombatPower ?? 100000;
        var rank = team.Members.FirstOrDefault()?.Snapshot?.BattlefieldRankId ?? 1;
        var win = 0;
        var lose = 0;
        var leader = team.Members.FirstOrDefault(m => m.WxId == team.LeaderWxId);
        if (leader?.WxId is not null)
        {
            var p = db.Players.AsNoTracking().FirstOrDefault(x => x.WxId == leader.WxId);
            if (p is not null)
            {
                var aux = BattlefieldStateHelper.LoadAux(p);
                win = aux.WinStreak;
                lose = aux.LoseStreak;
                rank = p.BattlefieldRankId;
            }
        }
        for (var i = 0; i < need; i++)
        {
            var slot = team.Members.Count + 1;
            var ai = aiFactory.Create(slot, anchor, rank, win, lose, isCaptain: false);
            team.Members.Add(new BattlefieldTeamMember { Slot = slot, IsAi = true, Snapshot = ai });
        }
    }

    private BattlefieldTeamState CreateSoloTeam(BattlefieldQueueEntry solo, string slotKey)
    {
        var p = db.Players.AsNoTracking().First(x => x.WxId == solo.WxId);
        var team = new BattlefieldTeamState
        {
            Id = Guid.NewGuid().ToString("N")[..12],
            LeaderWxId = solo.WxId,
            SlotKey = slotKey,
            Members = [new BattlefieldTeamMember { Slot = 1, WxId = solo.WxId, Snapshot = ToParticipant(p, 1, true, solo.ChatId) }]
        };
        FillAi(team);
        return team;
    }

    private BattlefieldTeamState CreateAiEnemyTeam(BattlefieldTeamState friendly, string slotKey)
    {
        var anchor = friendly.Members.Where(m => m.Snapshot is not null).Average(m => m.Snapshot!.CombatPower);
        var rank = friendly.Members.Max(m => m.Snapshot?.BattlefieldRankId ?? 1);
        var team = new BattlefieldTeamState
        {
            Id = Guid.NewGuid().ToString("N")[..12],
            LeaderWxId = "",
            SlotKey = slotKey,
            Members = []
        };
        for (var i = 1; i <= config.BattlefieldRules.TeamMaxSize; i++)
        {
            var ai = aiFactory.Create(i, (long)anchor, rank, 0, 0, i == 1);
            team.Members.Add(new BattlefieldTeamMember { Slot = i, IsAi = true, Snapshot = ai });
        }
        return team;
    }

    private static BattlefieldMatchInstance CloneMatch(string slotKey, BattlefieldTeamState a, BattlefieldTeamState b, DateTimeOffset start) =>
        new() { SlotKey = slotKey + "-" + Guid.NewGuid().ToString("N")[..6], StartUtc = start, TeamA = a, TeamB = b, Locked = true, AiFilled = true };

    private static BattlefieldTeamState? ResolvePlayerSide(BattlefieldMatchInstance match, string wxId)
    {
        if (match.TeamA.Members.Any(m => m.WxId == wxId)) return match.TeamA;
        if (match.TeamB.Members.Any(m => m.WxId == wxId)) return match.TeamB;
        return null;
    }

    private static string FormatMemberLine(BattlefieldTeamMember m)
    {
        var s = m.Snapshot;
        if (s is null) return $"{m.Slot}.（空）";
        var cap = s.IsCaptain ? "👑" : "";
        var ai = s.IsAi ? "[AI]" : "";
        return $"{s.Slot}.{cap}{s.DisplayName}{ai} {s.RealmName} 战力{s.CombatPower} 生命{s.Hp} 灵力{s.Spirit} 魂力{s.Soul} 领域{s.Domain}";
    }

    private BattlefieldParticipantSnapshot ToParticipant(PlayerEntity p, int slot, bool captain, string? chatId)
    {
        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        return new BattlefieldParticipantSnapshot
        {
            Slot = slot,
            WxId = p.WxId,
            DisplayName = p.NickName ?? p.WxId,
            IsCaptain = captain,
            IsAi = false,
            RealmName = p.RealmName,
            CombatPower = snap.CombatPower,
            Hp = snap.MaxHp,
            Spirit = snap.CombatPower / 2,
            Soul = snap.CombatPower / 4,
            Domain = "—",
            BattlefieldRankId = p.BattlefieldRankId,
            ChatId = chatId
        };
    }

    private async Task ClearTeamMembersAsync(BattlefieldTeamState team, CancellationToken ct)
    {
        foreach (var m in team.Members.Where(x => x.WxId is not null))
        {
            var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == m.WxId, ct);
            if (p is null) continue;
            var aux = BattlefieldStateHelper.LoadAux(p);
            ClearTeamRef(aux);
            BattlefieldStateHelper.SaveAux(p, aux);
        }
        await db.SaveChangesAsync(ct);
    }

    private async Task CancelMatchClearTeamAsync(PlayerEntity p, BattlefieldAuxState aux, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(aux.TeamId))
            return;
        var team = store.GetTeam(aux.TeamId);
        if (team is null)
        {
            ClearTeamRef(aux);
            return;
        }

        if (team.LeaderWxId == p.WxId)
        {
            await ClearTeamMembersAsync(team, ct);
            store.RemoveTeam(team.Id);
            ClearTeamRef(aux);
            return;
        }

        team.Members.RemoveAll(m => m.WxId == p.WxId);
        if (team.Members.Count == 0)
            store.RemoveTeam(team.Id);
        else
            store.SaveTeam(team);
        ClearTeamRef(aux);
    }

    private static void ClearTeamRef(BattlefieldAuxState aux)
    {
        aux.TeamId = null;
        aux.TeamSlot = 0;
        aux.PendingInviteTeamId = null;
        aux.CombatLocked = false;
    }

    private async Task<bool> IsInOtherCombatAsync(string wxId, CancellationToken ct) =>
        await combat.IsInCombatAsync(wxId, ct) ||
        await db.Players.AsNoTracking().AnyAsync(p => p.WxId == wxId && (p.InArena || p.PartyId != null), ct);

    private static bool IsBanned(BattlefieldAuxState aux) =>
        aux.BannedUntil is not null && aux.BannedUntil > DateTimeOffset.UtcNow;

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

    private BattlefieldSlotInfo ResolveGmTestSlot(DateTimeOffset utcNow)
    {
        var slot = BattlefieldSchedule.ResolveRegistrationSlot(utcNow, Schedule, Tz);
        if (slot is not null) return slot;
        var local = BattlefieldSchedule.ToLocal(utcNow, Tz);
        var first = local.Date.AddHours(Schedule.DailyOpenHour)
            .AddMinutes(Schedule.FirstBattleMinutesAfterOpen > 0
                ? Schedule.FirstBattleMinutesAfterOpen
                : Schedule.SlotIntervalMinutes);
        return BattlefieldSchedule.BuildSlot(first, Schedule, Tz);
    }
}
