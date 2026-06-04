using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Combat;
using Xiuxian.Game.Abstractions.Players;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.MapBoss;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Pvp;
using Xiuxian.Game.Core.Constitution;
using Xiuxian.Game.Core.Domain;
using Xiuxian.Game.Core.DaoFruit;
using Xiuxian.Game.Core.SpiritualRoot;
using Xiuxian.Game.Core.ExpeditionDungeons;
using Xiuxian.Game.Core.RunRing;
using Xiuxian.Game.Core.Team;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Combat;

public sealed class RealtimeCombatService(
    XiuxianDbContext db,
    GameConfigStore config,
    IPlayerService players) : IRealtimeCombatService
{
    private const int CommandCooldownSeconds = 5;
    private const int AttackCooldownSeconds = 2;
    private const int SkillCooldownSeconds = 6;
    private const int BossFightMinutes = 4;

    private static readonly ConcurrentDictionary<string, CombatSession> Sessions = new();
    private static readonly ConcurrentDictionary<string, RealtimeBattleResult> BattleResults = new();
    private static readonly CombatSkillHit DefenseSkill = new("defend", "防御", 0);
    private static readonly ICombatFlowStrategy NormalFlowStrategy = new NormalCombatFlowStrategy();
    private static readonly ICombatFlowStrategy TeamFlowStrategy = new TeamCombatFlowStrategy();

    public Task<RealtimeBattleResult?> ConsumeBattleResultAsync(string wxId, CancellationToken cancellationToken = default)
    {
        if (BattleResults.TryRemove(wxId, out var hit))
            return Task.FromResult<RealtimeBattleResult?>(hit);
        return Task.FromResult<RealtimeBattleResult?>(null);
    }

    public async Task<(bool Ok, string Reply)> StartHardDungeonFightAsync(
        string leaderWxId,
        int dungeonId,
        int bossIndex,
        CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == leaderWxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (p.PartyId is null) return (false, "请先创建困难队伍");
        var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken);
        if (party is null || party.LeaderWxId != leaderWxId) return (false, "仅队长可开启战斗");

        var dungeon = config.HardDungeons.Dungeons.FirstOrDefault(x => x.Id == dungeonId);
        if (dungeon is null) return (false, "困难副本数据异常");
        var bosses = dungeon.Bosses.Count == 0
            ? [new HardDungeonBossDef { Name = dungeon.Name, Power = Math.Max(1, dungeon.MinCombatPower), Level = dungeon.MinLevel }]
            : dungeon.Bosses;
        if (bossIndex < 0 || bossIndex >= bosses.Count) return (false, "BOSS序号越界");
        var boss = bosses[bossIndex];
        var title = bossIndex >= bosses.Count - 1 ? "守关BOSS" : "BOSS";
        var displayName = bossIndex >= bosses.Count - 1 ? boss.Name : $"禁忌·{boss.Name}";
        var physique = dungeonId switch
        {
            3 when bossIndex >= 5 => "真龙体",
            4 when bossIndex >= 6 => "天魔圣体",
            _ => ""
        };
        var domain = dungeonId switch
        {
            3 when bossIndex >= 5 => "时空领域",
            4 when bossIndex >= 6 => "魔神降世",
            _ => ""
        };
        return await StartScriptedDungeonFightAsync(
            leaderWxId,
            party,
            $"困难副本-{dungeon.Name}",
            displayName,
            boss.Level,
            Math.Max(1, boss.Power),
            boss.Skills.FirstOrDefault() ?? "影魔乱舞",
            boss.SkillPowerBonus <= 0 ? 1.30 : boss.SkillPowerBonus,
            "hard",
            dungeonId,
            null,
            bossIndex,
            TimeSpan.FromMinutes(30),
            title,
            physique,
            domain,
            "",
            cancellationToken);
    }

    public async Task<(bool Ok, string Reply)> StartExpeditionFightAsync(
        string leaderWxId,
        string campaignKey,
        int bossIndex,
        CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == leaderWxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        PartyEntity? party = null;
        if (p.PartyId is not null)
        {
            party = await db.Parties.FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken);
            if (party is not null && party.LeaderWxId != leaderWxId) return (false, "仅队长可开启战斗");
        }

        var campaign = config.Expedition.Campaigns.FirstOrDefault(x => x.Key == campaignKey);
        if (campaign is null) return (false, "征伐数据异常");
        if (bossIndex < 0 || bossIndex >= campaign.Bosses.Count) return (false, "征伐BOSS序号越界");
        var boss = campaign.Bosses[bossIndex];
        return await StartScriptedDungeonFightAsync(
            leaderWxId,
            party,
            $"征伐-{campaign.Name}",
            boss.Name,
            200 + bossIndex * 8,
            Math.Max(1, boss.Power),
            boss.Skills.FirstOrDefault() ?? "影魔乱舞",
            boss.SkillPowerBonus <= 0 ? 1.20 : boss.SkillPowerBonus,
            "expedition",
            null,
            campaignKey,
            bossIndex,
            TimeSpan.FromMinutes(30),
            "BOSS",
            "",
            boss.Domain,
            "",
            cancellationToken);
    }

    public async Task<(bool Ok, string Reply)> StartExpeditionDungeonFightAsync(
        string leaderWxId,
        int dungeonId,
        long bossPower,
        bool hard,
        CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == leaderWxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (p.PartyId is null) return (false, "请先创建征伐队伍");
        var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == p.PartyId, cancellationToken);
        if (party is null || party.LeaderWxId != leaderWxId) return (false, "仅队长可开启战斗");

        var list = hard ? config.ExpeditionDungeons.HardDungeons : config.ExpeditionDungeons.Dungeons;
        var src = list.FirstOrDefault(x => x.Id == dungeonId);
        if (src is null) return (false, "征伐副本数据异常");
        var dungeon = ExpeditionDungeonDefaults.Enrich(ExpeditionDungeonDefaults.Clone(src), hard);
        var flow = ExpeditionDungeonFlows.ForTier(hard);
        var title = hard ? "困难征伐副本" : "征伐副本";
        return await StartScriptedDungeonFightAsync(
            leaderWxId,
            party,
            $"{title}-{dungeon.Name}",
            dungeon.BossName,
            dungeon.BossLevel,
            Math.Max(1, bossPower),
            dungeon.Skills.FirstOrDefault() ?? "神魔乱舞",
            dungeon.SkillPowerBonus <= 0 ? 1.25 : dungeon.SkillPowerBonus,
            flow,
            dungeonId,
            null,
            0,
            TimeSpan.FromMinutes(60),
            "BOSS",
            dungeon.Physique,
            dungeon.Domain,
            dungeon.SpecialSoulSkill,
            cancellationToken);
    }

    public async Task<bool> IsInCombatAsync(string wxId, CancellationToken cancellationToken = default) =>
        await Task.FromResult(FindSession(wxId) is not null);

    public Task<bool> IsInRunRingTaofaAsync(string wxId, CancellationToken cancellationToken = default) =>
        Task.FromResult(FindSession(wxId) is { Mode: CombatMode.RunRingTaofa });

    public async Task<(bool Handled, string? Reply)> TryHandleCombatInputAsync(
        string wxId, string inputText, CancellationToken cancellationToken = default)
    {
        var session = FindSession(wxId);
        if (session is null)
            return (false, null);

        var cmd = inputText.Trim();
        if (cmd.StartsWith('【')) return (false, null);

        if (cmd.Equals("A", StringComparison.OrdinalIgnoreCase) ||
            cmd.Equals("a", StringComparison.OrdinalIgnoreCase) ||
            cmd.Equals("普攻", StringComparison.OrdinalIgnoreCase))
            return (true, await ExecuteAttackAsync(session, wxId, null, cancellationToken));
        if (cmd.Equals("防御", StringComparison.OrdinalIgnoreCase) &&
            session.Mode == CombatMode.Dungeon)
            return (true, await ExecuteAttackAsync(session, wxId, DefenseSkill, cancellationToken));

        if (session.Mode == CombatMode.Dungeon
            && ExpeditionDungeonFlows.IsFlow(session.Flow)
            && session.Team.TryGetValue(wxId, out var petMe)
            && petMe.PetrifyRoundsLeft > 0
            && (cmd.Equals("BOSS#A", StringComparison.OrdinalIgnoreCase)
                || cmd.Equals("A", StringComparison.OrdinalIgnoreCase)
                || cmd.Equals("a", StringComparison.OrdinalIgnoreCase)))
        {
            var msg = ExpeditionDungeonCombatEngine.TryMarkPetrifiedReady(petMe);
            if (!string.IsNullOrWhiteSpace(msg))
                return (true, msg);
        }

        var skill = ResolveSkillForSession(session, wxId, cmd);
        if (skill is not null)
            return (true, await ExecuteAttackAsync(session, wxId, skill, cancellationToken));

        if (skill is null && !string.IsNullOrEmpty(cmd) && cmd.Length <= 16)
            return (true, ZhengfaTexts.CombatRootMismatch);

        return (true, "⚔战斗中：发【A】或 boss#A，或发已学技能名。【退出战斗】可放弃。");
    }

    public async Task<(bool Ok, string Reply)> StartBossFightAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var map = config.Maps.Maps.FirstOrDefault(m => m.Id == p.CurrentMapId);
        if (map is null || map.BossPower <= 0) return (false, "当前地图无守护兽。");

        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        var bossName = string.IsNullOrEmpty(map.BossName) ? $"{map.Name}·守护兽" : map.BossName;
        var bossHp = Math.Max(map.BossPower * 8, 10000L);
        var bossAtk = map.BossPower;
        var playerMp = Math.Max(500, snap.MaxHp / 10);
        Sessions[wxId] = new CombatSession
        {
            WxId = wxId,
            Mode = CombatMode.Boss,
            MapId = map.Id,
            PlayerHp = snap.MaxHp,
            PlayerMaxHp = snap.MaxHp,
            PlayerMp = playerMp,
            PlayerMaxMp = playerMp,
            EnemyName = bossName,
            EnemyHp = bossHp,
            EnemyMaxHp = bossHp,
            EnemyAtk = bossAtk,
            EnemyDef = bossAtk / 2,
            FightEndsAt = DateTimeOffset.UtcNow.AddMinutes(BossFightMinutes),
            RewardCult = map.BossPower * 2,
            RewardStones = map.BossPower
        };

        return (true, ZhengfaNarratives.BossChallengeIntro(map.Name, bossName, bossHp, bossAtk));
    }

    public async Task<(bool Ok, string Reply)> StartRunRingTaofaAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var state = RunRingStateHelper.Load(p);
        if (state.TaskType != RunRingTaskTypes.MapTaofa)
            return (false, "当前跑环不是讨伐任务，请查看【跑环】。");
        if (state.TaofaDone)
            return (false, "讨伐已完成，请【提交跑环】。");
        if (state.TaofaMapId <= 0)
            return (false, "讨伐目标未生成，请重新【跑环】刷新任务。");

        var map = config.Maps.Maps.FirstOrDefault(m => m.Id == state.TaofaMapId);
        if (map is null) return (false, "讨伐地图不存在。");
        if (p.CurrentMapId != state.TaofaMapId)
            return (false, $"请先【移动地图#{state.TaofaMapId}】进入【{map.Name}】再【跑环讨伐】。");
        if (FindSession(wxId) is not null)
            return (false, "已在讨伐战中，发 A 或技能名攻击。");

        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        var mobLevel = Math.Max(1, Math.Min(p.Level, map.UnlockLevel + 5));
        var flags = PlayerFlagsHelper.Load(p);
        var mercBoost = flags.ActiveMercenary == "taofa_boost";
        var powerMul = mercBoost ? 0.85 : 1.0;
        if (mercBoost)
        {
            flags.ActiveMercenary = null;
            PlayerFlagsHelper.Save(p, flags);
        }
        var mobHp = (long)(Math.Max(3000, mobLevel * 80 + map.BossPower / 3) * powerMul);
        var mobAtk = (long)(Math.Max(200, mobLevel * 15 + map.BossPower / 20) * powerMul);
        var mp = Math.Max(400, snap.MaxHp / 10);

        Sessions[wxId] = new CombatSession
        {
            WxId = wxId,
            Mode = CombatMode.RunRingTaofa,
            MapId = map.Id,
            PlayerHp = snap.MaxHp,
            PlayerMaxHp = snap.MaxHp,
            PlayerMp = mp,
            PlayerMaxMp = mp,
            EnemyName = $"{map.Name}·讨伐怪",
            EnemyHp = mobHp,
            EnemyMaxHp = mobHp,
            EnemyAtk = mobAtk,
            EnemyDef = mobAtk / 2,
            FightEndsAt = DateTimeOffset.UtcNow.AddMinutes(BossFightMinutes),
            RunRingMobLevel = mobLevel
        };

        return (true, $"""
            开始进行讨伐
            ================
            👹{map.Name}·讨伐怪
            🧚‍♂等级：{mobLevel}
            🩸生命：{mobHp}
            🗡攻击：{mobAtk}
            🛡防御：{mobAtk / 2}
            ====================
            @我 发 A 或已学技能名参与讨伐
            ❗︎讨伐成功后可【提交跑环】
            {(mercBoost ? "\n⚔️雇佣散修助战：敌方战力-15%" : "")}
            """);
    }

    public async Task<(bool Ok, string Reply)> StartArenaFightAsync(string wxId, string targetNick, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (!p.InArena) return (false, "请先【进入比武场】");
        targetNick = targetNick.Trim();
        var candidates = await db.Players
            .Where(x => x.InArena && x.WxId != wxId && x.NickName == targetNick)
            .ToListAsync(ct);
        if (candidates.Count == 0)
        {
            var inArena = await db.Players.AsNoTracking()
                .Where(x => x.InArena && !string.IsNullOrEmpty(x.NickName))
                .Select(x => x.NickName)
                .Take(8)
                .ToListAsync(ct);
            var hint = inArena.Count > 0 ? $"\n场内昵称：{string.Join("、", inArena)}" : "";
            return (false, $"比武场内未找到唯一昵称【{targetNick}】{hint}");
        }
        if (candidates.Count > 1)
            return (false, $"昵称【{targetNick}】重复，请联系管理员处理");
        var target = candidates[0];
        if (Sessions.ContainsKey(wxId)) return (false, "你已在战斗中");
        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        var oppSnap = AttributeCalculator.ToSnapshot(target, config.GetExpToNext(target.Level), config);
        var oppMp = Math.Max(500, oppSnap.MaxHp / 10);
        Sessions[wxId] = new CombatSession
        {
            WxId = wxId,
            Mode = CombatMode.Arena,
            OpponentWxId = target.WxId,
            OpponentPlayerId = target.Id,
            PlayerHp = snap.MaxHp,
            PlayerMaxHp = snap.MaxHp,
            PlayerMp = Math.Max(500, snap.MaxHp / 10),
            PlayerMaxMp = Math.Max(500, snap.MaxHp / 10),
            EnemyName = target.NickName ?? targetNick,
            EnemyHp = oppSnap.MaxHp,
            EnemyMaxHp = oppSnap.MaxHp,
            EnemyMp = oppMp,
            EnemyMaxMp = oppMp,
            EnemyAtk = oppSnap.Attack
        };
        return (true, $"""
            ⚔比武场对决【{target.NickName}】
            @对方昵称 A/技能名 或 @我 A/技能 开战
            """);
    }

    public async Task<(bool Ok, string Reply)> StartRaidFightAsync(string wxId, long targetUid, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var target = await db.Players.FirstOrDefaultAsync(x => x.Id == targetUid, ct);
        if (target is null) return (false, "目标不存在");
        if (target.WxId == wxId) return (false, "不能突袭自己");
        if (p.CurrentMapId != target.CurrentMapId)
            return (false, "不在同一地图");
        if (string.IsNullOrEmpty(p.AfkType) && string.IsNullOrEmpty(target.AfkType))
            return (false, "需在历练/挖矿/采药地图中");
        var flags = PlayerFlagsHelper.Load(target);
        if (flags.TruceUntil is { } until && until > DateTimeOffset.UtcNow)
            return (false, $"对方免战中，{until.LocalDateTime:HH:mm}前无法突袭");
        if (Sessions.ContainsKey(wxId)) return (false, "你已在战斗中");
        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        var oppSnap = AttributeCalculator.ToSnapshot(target, config.GetExpToNext(target.Level), config);
        var oppMp = Math.Max(500, oppSnap.MaxHp / 10);
        Sessions[wxId] = new CombatSession
        {
            WxId = wxId,
            Mode = CombatMode.WildernessPk,
            OpponentWxId = target.WxId,
            OpponentPlayerId = target.Id,
            TargetWasRedName = target.RedName >= 100,
            PlayerHp = snap.MaxHp,
            PlayerMaxHp = snap.MaxHp,
            PlayerMp = Math.Max(500, snap.MaxHp / 10),
            PlayerMaxMp = Math.Max(500, snap.MaxHp / 10),
            EnemyName = target.NickName ?? $"UID{target.Id}",
            EnemyHp = oppSnap.MaxHp,
            EnemyMaxHp = oppSnap.MaxHp,
            EnemyMp = oppMp,
            EnemyMaxMp = oppMp,
            EnemyAtk = oppSnap.Attack
        };
        return (true, $"""
            😈突袭【{target.NickName}】
            boss#A/技能名 或 @我 A/技能 开始战斗
            ❗︎回血技能无法回复该战斗时生命
            """);
    }

    public async Task<(bool Ok, string Reply)> StartLundaoFightAsync(
        string wxId, string opponentName, long opponentPower, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (FindSession(wxId) is not null) return (false, "你已在战斗中");
        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        var enemyHp = Math.Max(opponentPower * 6, 8000);
        Sessions[wxId] = new CombatSession
        {
            WxId = wxId,
            Mode = CombatMode.Lundao,
            OpponentName = opponentName,
            OpponentPower = opponentPower,
            PlayerHp = snap.MaxHp,
            PlayerMaxHp = snap.MaxHp,
            PlayerMp = Math.Max(500, snap.MaxHp / 10),
            PlayerMaxMp = Math.Max(500, snap.MaxHp / 10),
            EnemyName = opponentName,
            EnemyHp = enemyHp,
            EnemyMaxHp = enemyHp,
            EnemyAtk = opponentPower,
            FightEndsAt = DateTimeOffset.UtcNow.AddMinutes(3)
        };
        return (true, $"""
            ⚔轮道对决【{opponentName}】战力约{opponentPower}
            发 A 或技能名（指令{CommandCooldownSeconds}秒，普攻{AttackCooldownSeconds}秒）
            【退出战斗】放弃
            """);
    }

    public async Task<(bool Ok, string Reply)> StartWildernessPkFightAsync(
        string wxId, long targetUid, CancellationToken cancellationToken = default) =>
        await StartRaidFightAsync(wxId, targetUid, cancellationToken);

    public async Task<(bool Ok, string Reply)> StartDuelFightAsync(
        string challengerWxId, string targetWxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == challengerWxId, cancellationToken);
        var t = await db.Players.FirstOrDefaultAsync(x => x.WxId == targetWxId, cancellationToken);
        if (p is null || t is null) return (false, "决斗双方须已注册");
        if (FindSession(challengerWxId) is not null || FindSession(targetWxId) is not null)
            return (false, "一方已在战斗中");
        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        var opp = AttributeCalculator.ToSnapshot(t, config.GetExpToNext(t.Level), config);
        Sessions[challengerWxId] = new CombatSession
        {
            WxId = challengerWxId,
            Mode = CombatMode.Duel,
            OpponentWxId = targetWxId,
            OpponentPlayerId = t.Id,
            PlayerHp = snap.MaxHp,
            PlayerMaxHp = snap.MaxHp,
            PlayerMp = Math.Max(500, snap.MaxHp / 10),
            PlayerMaxMp = Math.Max(500, snap.MaxHp / 10),
            EnemyName = t.NickName ?? $"UID{t.Id}",
            EnemyHp = opp.MaxHp,
            EnemyMaxHp = opp.MaxHp,
            EnemyAtk = opp.Attack
        };
        return (true, $"""
            ⚔决斗开始！双方发 A/技能名
            【{p.NickName}】vs【{t.NickName}】【认输】结束
            """);
    }

    public async Task<(bool Ok, string Reply)> StartXianNuDuelAsync(
        string wxId, long opponentUid, long betCrystals, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var opp = await db.Players.FirstOrDefaultAsync(x => x.Id == opponentUid, cancellationToken);
        if (opp is null) return (false, "对手不存在");
        var cfg = config.XianNu;
        if (betCrystals < cfg.MinBetCrystals || betCrystals > cfg.MaxBetCrystals)
            return (false, $"赌注灵晶范围 {cfg.MinBetCrystals}-{cfg.MaxBetCrystals}");
        if (p.SpiritCrystals < betCrystals) return (false, "灵晶不足");

        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        var oppSnap = AttributeCalculator.ToSnapshot(opp, config.GetExpToNext(opp.Level), config);
        Sessions[wxId] = new CombatSession
        {
            WxId = wxId,
            Mode = CombatMode.XianNu3v3,
            OpponentWxId = opp.WxId,
            BetCrystals = betCrystals,
            PlayerHp = snap.MaxHp,
            PlayerMaxHp = snap.MaxHp,
            PlayerMp = Math.Max(500, snap.MaxHp / 10),
            PlayerMaxMp = Math.Max(500, snap.MaxHp / 10),
            EnemyName = opp.NickName ?? $"UID{opp.Id}",
            EnemyHp = oppSnap.MaxHp,
            EnemyMaxHp = oppSnap.MaxHp,
            EnemyAtk = oppSnap.Attack
        };
        p.SpiritCrystals -= betCrystals;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"""
            ⚔仙奴3V3押注战！对手【{opp.NickName ?? opp.Id.ToString()}】赌注{betCrystals}灵晶
            发【A】或技能名开战（指令{CommandCooldownSeconds}秒间隔）
            """);
    }

    public async Task<(bool Ok, string Reply)> StartDungeonFightAsync(
        string leaderWxId,
        long partyId,
        int dungeonId,
        CancellationToken cancellationToken = default)
    {
        var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == partyId, cancellationToken);
        if (party is null) return (false, "队伍不存在。");
        if (party.LeaderWxId != leaderWxId) return (false, "仅队长可开启战斗。");

        var dungeon = config.Dungeons.Dungeons.FirstOrDefault(x => x.Id == dungeonId);
        if (dungeon is null) return (false, "副本数据异常。");

        var memberWxIds = TeamHelper.ParseMembers(party)
            .Where(x => !x.StartsWith("baby:", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (memberWxIds.Count == 0) return (false, "队伍没有可参战成员。");

        foreach (var wx in memberWxIds)
            if (FindSession(wx) is not null)
                return (false, "队伍中有人正在战斗，无法开始副本。");

        var members = new List<PlayerEntity>();
        foreach (var wx in memberWxIds)
        {
            var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wx, cancellationToken);
            if (p is not null) members.Add(p);
        }
        if (members.Count == 0) return (false, "队伍成员数据异常。");

        var bossHp = ScaledDungeonBossHp(dungeon, members.Count);
        var bossAtk = Math.Max(100, dungeon.BossPower / 7);
        var session = new CombatSession
        {
            WxId = leaderWxId,
            Mode = CombatMode.Dungeon,
            PartyId = party.Id,
            DungeonId = dungeon.Id,
            ParticipantWxIds = memberWxIds,
            EnemyName = DungeonBossName(dungeon),
            EnemyHp = bossHp,
            EnemyMaxHp = bossHp,
            EnemyAtk = bossAtk,
            EnemyDef = Math.Max(80, dungeon.BossPower / 12),
            BossSkillName = dungeon.Skills.FirstOrDefault() ?? "樱景幻灭杀",
            BossSkillPower = dungeon.Skills.Count == 0 ? 1.0 : Math.Max(1.0, dungeon.SkillPowerBonus),
            FightEndsAt = DateTimeOffset.UtcNow.AddMinutes(30)
        };

        foreach (var member in members)
            session.Team[member.WxId] = CreateDungeonCombatant(member);

        foreach (var wx in memberWxIds)
            Sessions[wx] = session;

        party.Purpose = $"dungeon_active:{dungeon.Id}";
        await db.SaveChangesAsync(cancellationToken);

        return (true, $"""
            🚶🏻‍♂来到了首领区域
            这是一个开阔的战场，仿佛预示着即将到来的决战
            ================
            👹{session.EnemyName}
            🧚‍♂等级：{dungeon.MinLevel + 20}
            🩸生命：{session.EnemyHp}
            🗡攻击：{session.EnemyAtk}
            🛡防御：{session.EnemyDef}
            🎯命中：{dungeon.MinLevel * 12}
            💨闪避：{dungeon.MinLevel * 12}
            💢暴击：{dungeon.MinLevel * 12}
            🗿韧性：{dungeon.MinLevel * 12}
            ================
            @我 A/技能名字 开始战斗
            """);
    }

    public Task<string?> GetDungeonCombatStatusAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var session = FindSession(wxId);
        if (session is not { Mode: CombatMode.Dungeon })
            return Task.FromResult<string?>(null);

        var remain = session.FightEndsAt is null
            ? ""
            : $"\n剩余挑战时间:{Math.Max(0, (int)(session.FightEndsAt.Value - DateTimeOffset.UtcNow).TotalMinutes)}分{Math.Max(0, (session.FightEndsAt.Value - DateTimeOffset.UtcNow).Seconds)}秒";
        var members = session.Team.Values
            .Select(x => $"{(x.Dead ? "☠" : "👤")}{x.Name} 🩸{x.Hp}/{x.MaxHp} 🧿{x.Mp}/{x.MaxMp} 🔮{x.Soul}/{x.MaxSoul}");
        return Task.FromResult<string?>($"""
            ===🧙队伍状态🧙===
            队伍目标:【{session.EnemyName}】

            {string.Join("\n", members)}
            👹BOSS 🩸{session.EnemyHp}/{session.EnemyMaxHp}{remain}
            ==============
            【@我 A/技能名字】进行战斗
            """);
    }

    private CombatSession? FindSession(string wxId) =>
        Sessions.TryGetValue(wxId, out var s) ? s :
        Sessions.Values.FirstOrDefault(x => x.OpponentWxId == wxId);

    private async Task<string> ExecuteAttackAsync(
        CombatSession session, string attackerWxId, CombatSkillHit? skill, CancellationToken cancellationToken)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == attackerWxId, cancellationToken);
        if (p is null)
        {
            Sessions.TryRemove(session.WxId, out _);
            return "角色不存在，战斗结束。";
        }

        if (session.Mode == CombatMode.Dungeon)
            return await ExecuteDungeonAttackAsync(session, p, skill, cancellationToken);

        var profile = CombatEngagementProfile.For(session.Mode);
        var now = DateTimeOffset.UtcNow;
        if (session.FightEndsAt is { } end && now > end)
        {
            Sessions.TryRemove(session.WxId, out _);
            return session.Mode == CombatMode.RunRingTaofa
                ? "⏰讨伐超时，请重新【跑环讨伐】。"
                : "⏱挑战时间耗尽，战斗结束。";
        }

        if ((now - session.LastCommandAt).TotalSeconds < profile.CommandCooldownSeconds)
            return $"⏳指令冷却，请{(int)(profile.CommandCooldownSeconds - (now - session.LastCommandAt).TotalSeconds)}秒后再发";
        session.LastCommandAt = now;

        if (skill is null)
        {
            if ((now - session.LastBasicAttackAt).TotalSeconds < profile.AttackCooldownSeconds)
                return $"⏳普攻冷却{profile.AttackCooldownSeconds}秒";
            session.LastBasicAttackAt = now;
        }
        else
        {
            if (session.SkillCooldowns.TryGetValue(skill.Key, out var last) &&
                (now - last).TotalSeconds < profile.SkillCooldownSeconds)
                return $"⏳【{skill.Name}】冷却{profile.SkillCooldownSeconds}秒";
            session.SkillCooldowns[skill.Key] = now;
        }

        var constState = ConstitutionStateHelper.Load(p);
        var domainActive = constState.DomainEnabled;
        var (castOk, castErr) = SpiritualCombatResourceGate.ValidateSkillCast(
            skill, (int)session.PlayerMp, domainActive, config);
        if (!castOk)
            return castErr!;

        PlayerEntity? defenderPlayer = null;
        if (session.Mode == CombatMode.Duel && session.OpponentWxId is not null)
            defenderPlayer = await db.Players.AsNoTracking()
                .FirstOrDefaultAsync(x => x.WxId == session.OpponentWxId, cancellationToken);

        var stats = AttributeCalculator.CalcCombatStats(p, config);
        var spiritualCtx = BuildSpiritualContext(p, defenderPlayer, domainActive, config);
        var turn = CombatTurnResolver.Resolve(
            stats.Atk, session.EnemyAtk, skill, profile, config, spiritualCtx);
        var dmg = turn.DamageDealt;
        var isCrit = turn.IsCrit;

        var isChallengerSide = attackerWxId == session.WxId;
        if (session.Mode == CombatMode.Duel)
        {
            if (isChallengerSide)
                session.EnemyHp = Math.Max(0, session.EnemyHp - dmg);
            else
            {
                if (!TimeSpaceCombatPassives.ConsumePendingDodge(session))
                {
                    var passive = TimeSpaceCombatPassives.TryOnIncomingDamage(
                        session, p.WxId, session.PlayerHp, dmg, session.PlayerMaxHp, p, config);
                    if (passive is null)
                        session.PlayerHp = Math.Max(0, session.PlayerHp - dmg);
                }
                TimeSpaceCombatPassives.SnapshotPlayer(session, p.WxId, session.PlayerHp, session.PlayerMp);
            }
        }
        else
            session.EnemyHp = Math.Max(0, session.EnemyHp - dmg);

        if (session.Mode != CombatMode.Duel)
        {
            if (TimeSpaceCombatPassives.ConsumePendingDodge(session))
                turn = turn with { DamageTaken = 0 };
            else
            {
                var passiveLine = TimeSpaceCombatPassives.TryOnIncomingDamage(
                    session, p.WxId, session.PlayerHp, turn.DamageTaken, session.PlayerMaxHp, p, config);
                if (passiveLine is not null)
                {
                    var earlyNarr = ZhengfaNarratives.AttackNarrative(session.EnemyName, skill?.Name, isCrit).TrimEnd()
                                    + (isCrit ? "暴击💥" : "🗡");
                    TimeSpaceCombatPassives.SnapshotPlayer(session, p.WxId, session.PlayerHp, session.PlayerMp);
                    return $"""
                        {earlyNarr}{dmg}点伤害
                        {passiveLine}
                        我方剩余血量🩸{session.PlayerHp}/{session.PlayerMaxHp}
                        我方剩余灵力🧿{session.PlayerMp}/{session.PlayerMaxMp}
                        敌方剩余血量🩸{session.EnemyHp}/{session.EnemyMaxHp}
                        """;
                }
                session.PlayerHp = Math.Max(0, session.PlayerHp - turn.DamageTaken);
            }
        }
        TimeSpaceCombatPassives.SnapshotPlayer(session, p.WxId, session.PlayerHp, session.PlayerMp);
        CombatResourceRegen.TickMpSoul(session, config, now);
        if (skill is not null)
        {
            if (config.IsSpiritualRootGameplayActive && skill.SpiritCost > 0)
            {
                var mp = session.PlayerMp;
                SpiritualCombatResourceGate.ConsumeSpirit(ref mp, skill);
                session.PlayerMp = mp;
            }
            else
                session.PlayerMp = Math.Max(0, session.PlayerMp - profile.SkillMpCost);
        }

        if (session.Mode == CombatMode.Duel)
        {
            if (session.EnemyHp <= 0)
                return await FinishDuelAsync(session, session.WxId, session.OpponentWxId!, skill, dmg, cancellationToken);
            if (session.PlayerHp <= 0)
                return await FinishDuelAsync(session, session.OpponentWxId!, session.WxId, skill, dmg, cancellationToken);
        }
        else if (session.EnemyHp <= 0)
            return await FinishWinAsync(p, session, skill, dmg, isCrit, cancellationToken);
        else if (session.PlayerHp <= 0)
            return await FinishLoseAsync(p, session, cancellationToken);

        var remain = session.FightEndsAt is null
            ? ""
            : $"\n剩余挑战时间:{(int)(session.FightEndsAt.Value - now).TotalMinutes}分{(session.FightEndsAt.Value - now).Seconds}秒";
        var critMark = isCrit ? "暴击💥" : "🗡";
        var narr = ZhengfaNarratives.AttackNarrative(session.EnemyName, skill?.Name, isCrit).TrimEnd() + critMark;
        var enemyMpLine = session.Mode is CombatMode.Arena or CombatMode.RunRingTaofa
            ? $"\n敌方剩余灵力🧿{session.EnemyMp}/{session.EnemyMaxMp}"
            : "";
        if (session.Mode is CombatMode.Arena or CombatMode.RunRingTaofa)
            session.EnemyMp = Math.Max(0, session.EnemyMp - Random.Shared.Next(20, 60));
        return $"""
            {narr}{dmg}点伤害
            {ZhengfaNarratives.EnemyCounter(session.EnemyName, turn.DamageTaken)}
            我方剩余血量🩸{session.PlayerHp}/{session.PlayerMaxHp}
            我方剩余灵力🧿{session.PlayerMp}/{session.PlayerMaxMp}
            敌方剩余血量🩸{session.EnemyHp}/{session.EnemyMaxHp}{enemyMpLine}
            ❗︎回血技能无法回复该战斗时生命{remain}
            """;
    }

    private async Task<string> ExecuteDungeonAttackAsync(
        CombatSession session,
        PlayerEntity p,
        CombatSkillHit? skill,
        CancellationToken ct)
    {
        if (!session.Team.TryGetValue(p.WxId, out var me))
            return "你不在当前副本战斗中。";
        if (me.Dead || me.Hp <= 0)
            return "☠你已阵亡,无法战斗,等待队友胜利或则队长解散队伍";

        var now = DateTimeOffset.UtcNow;
        if (session.FightEndsAt is { } end && now > end)
        {
            await FinishDungeonFailAsync(session, ct);
            return "⌛副本挑战超过30分钟，队伍已退出副本。";
        }

        var profile = CombatEngagementProfile.For(CombatMode.Dungeon);
        if ((now - me.LastCommandAt).TotalSeconds < profile.CommandCooldownSeconds)
            return $"⌛指令冷却中，请{(int)(profile.CommandCooldownSeconds - (now - me.LastCommandAt).TotalSeconds)}秒后再发";
        me.LastCommandAt = now;

        var isDefense = skill?.Key == DefenseSkill.Key;
        var petrifiedExpedition = ExpeditionDungeonCombatEngine.IsActive(session.Flow) && me.PetrifyRoundsLeft > 0;
        if (!petrifiedExpedition)
        {
            if (skill is null)
            {
                if ((now - me.LastBasicAttackAt).TotalSeconds < profile.AttackCooldownSeconds)
                    return $"⌛普攻冷却{profile.AttackCooldownSeconds}秒";
                me.LastBasicAttackAt = now;
            }
            else if (!isDefense)
            {
                if (me.SkillCooldowns.TryGetValue(skill.Key, out var last) &&
                    (now - last).TotalSeconds < profile.SkillCooldownSeconds)
                    return $"⌛【{skill.Name}】冷却{profile.SkillCooldownSeconds}秒";
                me.SkillCooldowns[skill.Key] = now;

                if (config.IsSpiritualRootGameplayActive)
                {
                    var (castOk, castErr) = SpiritualCombatResourceGate.ValidateSkillCast(
                        skill, (int)me.Mp, me.DomainActive, config);
                    if (!castOk)
                        return castErr!;
                }
                else
                {
                    if (me.Mp < profile.SkillMpCost)
                        return $"🧿灵力不足，释放【{skill.Name}】需要{profile.SkillMpCost}灵力";
                    var soulCost = Math.Max(10, profile.SkillMpCost / 2);
                    if (me.Soul < soulCost)
                        return $"🔮魂力不足，释放【{skill.Name}】需要{soulCost}魂力";
                    me.Mp = Math.Max(0, me.Mp - profile.SkillMpCost);
                    me.Soul = Math.Max(0, me.Soul - soulCost);
                }
            }
        }

        var flowStrategy = ResolveCombatFlowStrategy(session.Flow);
        var actorValidation = flowStrategy.ValidateActor(session, p, me);
        if (!string.IsNullOrWhiteSpace(actorValidation))
            return actorValidation;

        long dealtDamage;
        var crit = false;
        string actionLine;
        if (ExpeditionDungeonCombatEngine.IsActive(session.Flow))
        {
            actionLine = ExpeditionDungeonCombatEngine.ResolvePlayerAction(session, me, p, skill, profile, config);
            dealtDamage = session.EnemyMaxHp - session.EnemyHp;
            crit = actionLine.Contains("💥", StringComparison.Ordinal);
        }
        else if (skill?.Key == DefenseSkill.Key)
        {
            me.DefendingThisRound = true;
            me.LastPrepLabel = "准备释放防御";
            actionLine = $"【{me.Name}】准备释放防御";
            dealtDamage = 0;
            me.HasActedThisRound = true;
        }
        else
        {
            var stats = AttributeCalculator.CalcCombatStats(p, config);
            var spiritualCtx = BuildSpiritualContext(p, defenderPlayer: null, me.DomainActive, config);
            var turn = CombatTurnResolver.Resolve(
                stats.Atk, session.EnemyAtk, skill, profile, config, spiritualCtx);
            dealtDamage = turn.DamageDealt;
            if (config.IsSpiritualRootGameplayActive && skill is not null && skill.SpiritCost > 0)
            {
                var mp = me.Mp;
                SpiritualCombatResourceGate.ConsumeSpirit(ref mp, skill);
                me.Mp = mp;
            }
            crit = turn.IsCrit;
            session.EnemyHp = Math.Max(0, session.EnemyHp - dealtDamage);
            var actionName = skill?.Name ?? "普通攻击";
            me.LastPrepLabel = skill is null ? "已普攻" : $"准备释放{actionName}";
            actionLine = $"【{me.Name}】对【{session.EnemyName}】使出{actionName}造成{(crit ? "💥" : "🗡")}{dealtDamage}伤害";
            me.HasActedThisRound = true;
        }
        session.TurnActions.Add(actionLine);
        if (session.EnemyHp <= 0)
            return await FinishDungeonWinAsync(session, p, skill, dealtDamage, crit, ct);

        if (!flowStrategy.RequireAllAliveMembersActBeforeBossCounter)
        {
            session.DungeonRound++;
            var isFinalTwo = session.DungeonId is 11 or 12;
            var normalBossUsesSkill = isFinalTwo &&
                                session.BossSkillPower > 1 &&
                                !session.BossSkillTriggered &&
                                session.DungeonRound % 4 == 0;
            if (normalBossUsesSkill) session.BossSkillTriggered = true;
            var normalBossSkillName = normalBossUsesSkill ? session.BossSkillName : "普通攻击";
            var target = me;
            var baseTaken = Math.Max(1, session.EnemyAtk / 2 + Random.Shared.Next(profile.CounterDamageMin, profile.CounterDamageMax + 1));
            var scaledTaken = normalBossUsesSkill ? Math.Max(1, (long)(baseTaken * session.BossSkillPower)) : baseTaken;
            target.Hp = Math.Max(0, target.Hp - scaledTaken);
            if (target.Hp <= 0) target.Dead = true;

            foreach (var member in session.Team.Values.Where(x => !x.Dead && x.Hp > 0))
            {
                member.HasActedThisRound = false;
                member.DefendingThisRound = false;
            }

            if (session.Team.Values.All(x => x.Dead || x.Hp <= 0))
            {
                await FinishDungeonFailAsync(session, ct);
                return "☠全员阵亡，副本挑战失败，队伍已退出副本。";
            }

            var remainNormal = session.FightEndsAt is null
                ? ""
                : $"\n剩余挑战时间:{Math.Max(0, (int)(session.FightEndsAt.Value - now).TotalMinutes)}分{Math.Max(0, (session.FightEndsAt.Value - now).Seconds)}秒";
            var teamNormal = session.Team.Values.Select(x => $"{x.Name}:🩸{Math.Max(0, x.Hp)}/{x.MaxHp}");
            var nextWarnNormal = isFinalTwo && !session.BossSkillTriggered && (session.DungeonRound + 1) % 4 == 0
                ? $"\n‼下回合将发动【{session.BossSkillName}】"
                : "";
            session.TurnActions.Clear();
            return $"""
                [第{session.DungeonRound}回合]
                {actionLine}
                ---------------------
                【{session.EnemyName}】对【{target.Name}】使出{normalBossSkillName}造成🗡{scaledTaken}伤害
                ---------------------
                {string.Join("\n", teamNormal)}
                boss剩余血量🩸{session.EnemyHp}/{session.EnemyMaxHp}{remainNormal}{nextWarnNormal}
                """;
        }

        if (!ExpeditionDungeonCombatEngine.AllAliveReady(session))
            return ExpeditionDungeonCombatEngine.BuildWaitingReply(session);

        session.DungeonRound++;
        var isExpeditionDungeon = ExpeditionDungeonFlows.IsFlow(session.Flow);
        ExpeditionDungeonDef? expDungeon = null;
        if (isExpeditionDungeon && session.FlowDungeonId is int eid)
        {
            var list = string.Equals(session.Flow, ExpeditionDungeonFlows.Hard, StringComparison.Ordinal)
                ? config.ExpeditionDungeons.HardDungeons
                : config.ExpeditionDungeons.Dungeons;
            expDungeon = list.FirstOrDefault(x => x.Id == eid);
        }

        List<string> counterLines;
        string? nextWarn;
        if (isExpeditionDungeon)
        {
            (counterLines, nextWarn) = await ExpeditionDungeonCombatEngine.ResolveBossPhaseAsync(
                session, expDungeon, profile, config, AppendBossHitLineAsync, ct);
        }
        else
        {
            counterLines = [];
            nextWarn = null;
            var bossUsesSkill = session.BossSkillPower > 1 && session.DungeonRound % 4 == 0;
            var bossSkillName = bossUsesSkill ? session.BossSkillName : "普通攻击";
            var alive = session.Team.Values.Where(x => !x.Dead && x.Hp > 0).ToList();
            foreach (var target in alive)
                await AppendBossHitLineAsync(session, target, bossSkillName, bossUsesSkill ? session.BossSkillPower : 1.0, profile, counterLines, ct);
            if ((session.DungeonRound + 1) % 4 == 0)
                nextWarn = $"\n‼下回合将对【所有人】发动【{session.BossSkillName}】";
        }

        foreach (var member in session.Team.Values.Where(x => !x.Dead && x.Hp > 0))
        {
            member.HasActedThisRound = false;
            member.DefendingThisRound = false;
            member.LastPrepLabel = null;
        }

        var roundActions = session.TurnActions.ToList();
        session.TurnActions.Clear();
        if (session.Team.Values.All(x => x.Dead || x.Hp <= 0))
        {
            await FinishDungeonFailAsync(session, ct);
            return "☠全员阵亡，副本挑战失败，队伍已退出副本。";
        }

        var remain = session.FightEndsAt is null
            ? ""
            : $"\n剩余时间:{Math.Max(0, (int)(session.FightEndsAt.Value - now).TotalMinutes)}分{Math.Max(0, (session.FightEndsAt.Value - now).Seconds)}秒";
        var teamLines = session.Team.Values.Select(x => $"{x.Name}:🩸{Math.Max(0, x.Hp)}/{x.MaxHp}");
        return $"""
            [第{session.DungeonRound}回合]
            {string.Join("\n", roundActions)}
            ---------------------
            {string.Join("\n", counterLines)}
            ---------------------
            {string.Join("\n", teamLines)}
            boss剩余血量🩸{session.EnemyHp}/{session.EnemyMaxHp}{remain}{nextWarn ?? ""}
            """;
    }

    private async Task AppendBossHitLineAsync(
        CombatSession session,
        DungeonCombatant target,
        string bossSkillName,
        double powerScale,
        CombatEngagementProfile profile,
        List<string> counterLines,
        CancellationToken ct)
    {
        var targetEntity = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == target.WxId, ct);
        var dodge = targetEntity is null ? 0 : AttributeCalculator.CalcCombatStats(targetEntity, config).Dodge;
        var evadeRate = Math.Clamp(0.03 + dodge / 12000.0 + (target.DefendingThisRound ? 0.08 : 0.0), 0.03, 0.28);
        if (Random.Shared.NextDouble() < evadeRate)
        {
            counterLines.Add($"【{session.EnemyName}】对【{target.Name}】使出{bossSkillName}，被闪避");
            return;
        }

        var baseTaken = Math.Max(1, session.EnemyAtk / 2 + Random.Shared.Next(profile.CounterDamageMin, profile.CounterDamageMax + 1));
        var scaledTaken = Math.Max(1, (long)(baseTaken * powerScale));
        scaledTaken += DomainCombatResolver.CurseMarkDamageBonus(target);
        if (targetEntity is not null)
        {
            var domain = DomainCombatResolver.Resolve(targetEntity, config);
            scaledTaken = DomainCombatResolver.ApplyIncomingDamage(scaledTaken, domain);
        }
        if (target.DefendingThisRound)
            scaledTaken = Math.Max(1, scaledTaken * 2 / 3);
        var extra = powerScale > 1.2 ? Math.Max(0, scaledTaken / 10) : 0;
        if (targetEntity is not null)
        {
            if (TimeSpaceCombatPassives.ConsumePendingDodge(session))
                scaledTaken = 0;
            else
            {
                var passive = TimeSpaceCombatPassives.TryOnTeamMemberDamage(session, target, scaledTaken + extra, targetEntity, config);
                if (passive is not null)
                {
                    counterLines.Add(passive);
                    TimeSpaceCombatPassives.SnapshotCombatant(session, target);
                    return;
                }
            }
        }
        target.Hp = Math.Max(0, target.Hp - scaledTaken - extra);
        TimeSpaceCombatPassives.SnapshotCombatant(session, target);
        if (target.Hp <= 0) target.Dead = true;
        counterLines.Add($"【{session.EnemyName}】对【{target.Name}】使出{bossSkillName}造成🗡{scaledTaken}伤害{(extra > 0 ? $",💔额外伤害{extra}" : "")}");
    }

    private static ICombatFlowStrategy ResolveCombatFlowStrategy(string flow)
        => string.Equals(flow, "normal", StringComparison.OrdinalIgnoreCase) ? NormalFlowStrategy : TeamFlowStrategy;

    private async Task<string> FinishDungeonWinAsync(
        CombatSession session,
        PlayerEntity finisher,
        CombatSkillHit? skill,
        long lastDmg,
        bool isCrit,
        CancellationToken ct)
    {
        RemoveSession(session);
        if (session.Flow is "hard" or "expedition" or ExpeditionDungeonFlows.Normal or ExpeditionDungeonFlows.Hard)
        {
            string? victorySummary = null;
            if (session.Flow is ExpeditionDungeonFlows.Normal or ExpeditionDungeonFlows.Hard)
                victorySummary = await ExpeditionDungeonRunCompletion.CompleteVictoryAsync(
                    db, config, session, finisher, ct);

            var result = new RealtimeBattleResult(
                session.Flow,
                true,
                session.BossIndex,
                session.FlowDungeonId,
                session.FlowCampaignKey,
                RewardsSettled: victorySummary is not null,
                VictorySummary: victorySummary);
            foreach (var wx in session.ParticipantWxIds)
                BattleResults[wx] = result;
            var narrText = ZhengfaNarratives.AttackNarrative(session.EnemyName, skill?.Name, isCrit).TrimEnd();
            if (victorySummary is not null)
            {
                return $"""
                    {narrText}{(isCrit ? "暴击💢" : "🗡")}{lastDmg}点伤害
                    ====================
                    {victorySummary}
                    """;
            }
            var remain = session.FightEndsAt is null
                ? "\n副本剩余时间：无限制"
                : $"\n副本剩余时间：{Math.Max(0, (int)(session.FightEndsAt.Value - DateTimeOffset.UtcNow).TotalMinutes)}分{Math.Max(0, (session.FightEndsAt.Value - DateTimeOffset.UtcNow).Seconds)}秒";
            return $"""
                {narrText}{(isCrit ? "暴击💢" : "🗡")}{lastDmg}点伤害
                ====================
                结束当前战斗，全体恢复100%状态
                准备新的战斗吧！
                ====================
                【队伍状态】查看血量
                【开始挑战】队长开启战斗
                【继续挑战】队长开启下一场战斗
                {remain}
                """;
        }

        foreach (var wx in session.ParticipantWxIds)
        {
            var member = await db.Players.FirstOrDefaultAsync(x => x.WxId == wx, ct);
            if (member is null) continue;
            member.PendingDungeonId = session.DungeonId;
            var flags = PlayerFlagsHelper.Load(member);
            flags.PendingDungeonRewardAtUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            PlayerFlagsHelper.Save(member, flags);
            member.UpdatedAt = DateTimeOffset.UtcNow;
        }

        if (session.PartyId is { } partyId)
        {
            var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == partyId, ct);
            if (party is not null) party.Purpose = $"dungeon_done:{session.DungeonId}";
        }

        await db.SaveChangesAsync(ct);
        var narr = ZhengfaNarratives.AttackNarrative(session.EnemyName, skill?.Name, isCrit).TrimEnd();
        return $"""
            {narr}{(isCrit ? "暴击💢" : "🗡")}{lastDmg}点伤害
            敌方剩余血量🩸0/{session.EnemyMaxHp}
            成功击败了{session.EnemyName}，荣耀满载而归！
            ====================
            恭喜顺利通关
            【领取副本】获取副本奖励
            【退出队伍】放弃领取奖励直接退出
            5分钟后自动退出副本
            """;
    }

    private async Task FinishDungeonFailAsync(CombatSession session, CancellationToken ct)
    {
        RemoveSession(session);
        if (session.Flow is "hard" or "expedition" or ExpeditionDungeonFlows.Normal or ExpeditionDungeonFlows.Hard)
        {
            var result = new RealtimeBattleResult(
                session.Flow,
                false,
                session.BossIndex,
                session.FlowDungeonId,
                session.FlowCampaignKey);
            foreach (var wx in session.ParticipantWxIds)
                BattleResults[wx] = result;
            return;
        }
        if (session.PartyId is { } partyId)
        {
            var party = await db.Parties.FirstOrDefaultAsync(x => x.Id == partyId, ct);
            if (party is not null) party.Purpose = $"dungeon_done:{session.DungeonId}";
            await db.SaveChangesAsync(ct);
        }
    }

    private async Task<string> FinishWinAsync(
        PlayerEntity p, CombatSession session, CombatSkillHit? skill, long lastDmg, bool isCrit, CancellationToken ct)
    {
        Sessions.TryRemove(session.WxId, out _);
        if (session.Mode == CombatMode.RunRingTaofa)
        {
            var state = RunRingStateHelper.Load(p);
            state.TaofaDone = true;
            RunRingStateHelper.Save(p, state);
            p.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            return $"""
                {ZhengfaNarratives.AttackNarrative(session.EnemyName, skill?.Name, isCrit).TrimEnd()}{(isCrit ? "暴击💥" : "🗡")}{lastDmg}点伤害
                敌方剩余血量🩸0/{session.EnemyMaxHp}
                ✅讨伐成功，可进行【提交跑环】
                """;
        }

        if (session.Mode == CombatMode.Boss)
        {
            p.Cultivation += DaoFruitRewardHelper.ApplyCultivationMultiplier(p, session.RewardCult);
            p.SpiritStones += session.RewardStones;
            if (session.MapId >= p.MaxMapUnlocked)
            {
                var next = config.Maps.Maps.FirstOrDefault(m => m.Id == session.MapId + 1);
                if (next is not null) p.MaxMapUnlocked = next.Id;
            }
            await players.MarkMapBossClearedAsync(p.WxId, session.MapId, ct);
            var map = config.Maps.Maps.FirstOrDefault(m => m.Id == session.MapId);
            var codex = config.Codex.Entries.Where(e => e.MapId == session.MapId).ToList();
            var dropMsg = "";
            if (codex.Count > 0)
            {
                var state = CodexStateHelper.Load(p);
                var pick = codex[Random.Shared.Next(codex.Count)];
                state.Shards[pick.Id] = state.Shards.GetValueOrDefault(pick.Id) + 1;
                CodexStateHelper.Save(p, state);
                dropMsg = $"\n📖图鉴【{pick.Name}】碎片+1";
            }
            p.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            var nextMap = config.Maps.Maps.FirstOrDefault(m => m.Id == session.MapId + 1)?.Name;
            return $"""
                {ZhengfaNarratives.AttackNarrative(session.EnemyName, skill?.Name, isCrit).TrimEnd()}{(isCrit ? "暴击💥" : "🗡")}{lastDmg}点伤害
                {ZhengfaNarratives.BossWin(session.EnemyName, nextMap)}
                修为+{session.RewardCult} 灵石+{session.RewardStones}{dropMsg}
                """;
        }

        if (session.Mode == CombatMode.Arena && session.OpponentWxId is not null)
        {
            var target = await db.Players.FirstOrDefaultAsync(x => x.WxId == session.OpponentWxId, ct);
            var loot = 100L;
            if (target is not null)
            {
                target.InArena = false;
                var tFlags = PlayerFlagsHelper.Load(target);
                tFlags.ArenaRespawnUntil = DateTimeOffset.UtcNow.AddSeconds(30);
                PlayerFlagsHelper.Save(target, tFlags);
                target.UpdatedAt = DateTimeOffset.UtcNow;
            }
            p.SpiritStones += loot;
            p.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            var skillLabel = skill?.Name ?? "至尊平A";
            return $"""
                🧙【你】施展{skillLabel}，轰然击中【{session.EnemyName}】，造成🗡{lastDmg}点伤害
                敌方剩余血量🩸{session.EnemyHp}/{session.EnemyMaxHp}
                --------------------
                已击败了【{session.EnemyName}】
                获得了{loot}灵石
                """;
        }

        if (session.Mode == CombatMode.Lundao)
        {
            var cult = (long)(config.Lundao.WinCultivationBase * (1 + p.Level * 0.05));
            p.Cultivation += DaoFruitRewardHelper.ApplyCultivationMultiplier(p, cult);
            p.SpiritStones += config.Lundao.WinStonesBase;
            p.LundaoScore += Random.Shared.Next(15, 30);
            p.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            return $"""
                🎉轮道胜利【{session.EnemyName}】！
                修为+{cult} 灵石+{config.Lundao.WinStonesBase} 天梯分上升
                """;
        }

        if (session.Mode == CombatMode.WildernessPk && session.OpponentPlayerId is { } tid)
        {
            var target = await db.Players.FirstOrDefaultAsync(x => x.Id == tid, ct);
            var skillLabel = skill?.Name ?? "招式";
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"🧙使用{skillLabel}，造成🗡{lastDmg}，击败【{session.EnemyName}】");
            if (target is not null)
            {
                var (_, dropLine) = PvpLootHelper.ApplyKillLoot(p, target, session.TargetWasRedName);
                if (!session.TargetWasRedName)
                    PvpService.AddRedNameOnKill(p);
                sb.AppendLine(dropLine);
                var tFlags = PlayerFlagsHelper.Load(target);
                tFlags.HeavyWoundUntilUnix = (int)DateTimeOffset.UtcNow.AddMinutes(30).ToUnixTimeSeconds();
                PlayerFlagsHelper.Save(target, tFlags);
                target.UpdatedAt = DateTimeOffset.UtcNow;
            }
            p.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            sb.AppendLine("🤕对方重伤30分钟");
            return sb.ToString();
        }

        if (session.Mode == CombatMode.XianNu3v3 && session.BetCrystals > 0)
        {
            var cut = (long)(session.BetCrystals * 2 * (1 - config.XianNu.WinnerHouseCutPercent / 100.0));
            p.SpiritCrystals += cut;
            p.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            return $"🎉仙奴3V3胜利！获得灵晶{cut}（含双方赌注抽成后）";
        }

        return $"🎉战斗胜利！";
    }

    private async Task<string> FinishLoseAsync(PlayerEntity p, CombatSession session, CancellationToken ct)
    {
        Sessions.TryRemove(session.WxId, out _);
        if (session.Mode == CombatMode.Lundao)
        {
            p.Cultivation += config.Lundao.LoseCultivationBase;
            p.LundaoScore = Math.Max(0, p.LundaoScore - Random.Shared.Next(5, 12));
            p.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            return $"😞轮道落败【{session.EnemyName}】，修为+{config.Lundao.LoseCultivationBase}（安慰）";
        }

        if (session.Mode == CombatMode.Arena)
        {
            p.InArena = false;
            var flags = PlayerFlagsHelper.Load(p);
            flags.ArenaRespawnUntil = DateTimeOffset.UtcNow.AddSeconds(30);
            PlayerFlagsHelper.Save(p, flags);
            p.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            return "你已被击败,退出了比武场";
        }

        if (session.Mode == CombatMode.RunRingTaofa)
            return "💀你被讨伐怪击败，请休整后重新【跑环讨伐】。";

        if (session.Mode == CombatMode.WildernessPk)
            return "很遗憾你战败了";

        if (session.Mode == CombatMode.Duel)
            return "决斗落败";

        if (session.Mode == CombatMode.XianNu3v3)
        {
            var winner = await db.Players.FirstOrDefaultAsync(x => x.WxId == session.OpponentWxId, ct);
            if (winner is not null)
            {
                var cut = (long)(session.BetCrystals * 2 * (1 - config.XianNu.WinnerHouseCutPercent / 100.0));
                winner.SpiritCrystals += cut;
                winner.UpdatedAt = DateTimeOffset.UtcNow;
            }
            p.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            return "💀战斗落败，赌注已归胜方。";
        }
        return "很遗憾你战败了";
    }

    private async Task<string> FinishDuelAsync(
        CombatSession session, string winnerWx, string loserWx, CombatSkillHit? skill, long lastDmg, CancellationToken ct)
    {
        Sessions.TryRemove(session.WxId, out _);
        var winner = await db.Players.FirstAsync(x => x.WxId == winnerWx, ct);
        var loser = await db.Players.FirstAsync(x => x.WxId == loserWx, ct);
        var (_, dropLine) = PvpLootHelper.ApplyKillLoot(winner, loser, loser.RedName >= 100);
        PvpService.AddRedNameOnKill(winner, 50);
        winner.UpdatedAt = loser.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return $"⚔决斗结束！【{winner.NickName}】胜\n{dropLine}";
    }

    public Task<(bool Ok, string Reply)> ForfeitAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var session = FindSession(wxId);
        if (session?.Mode == CombatMode.Dungeon)
        {
            RemoveSession(session);
            return Task.FromResult((true, "已退出副本战斗。"));
        }
        if (session is null || !Sessions.TryRemove(session.WxId, out _))
            return Task.FromResult((false, "当前不在战斗中"));
        return Task.FromResult((true, "已退出战斗。"));
    }

    private CombatSkillHit? ResolveSkillForSession(CombatSession session, string wxId, string cmd)
    {
        var p = db.Players.AsNoTracking().FirstOrDefault(x => x.WxId == wxId);
        if (p is null)
            p = db.Players.AsNoTracking().FirstOrDefault(x => x.WxId == session.WxId);
        if (p is null && session.OpponentWxId is not null)
            p = db.Players.AsNoTracking().FirstOrDefault(x => x.WxId == session.OpponentWxId);
        return p is null ? null : CombatSkillResolver.Resolve(p, cmd, config);
    }

    private static string DungeonBossName(DungeonDef dungeon) =>
        string.IsNullOrWhiteSpace(dungeon.BossName) ? dungeon.Name : dungeon.BossName;

    private static long ScaledDungeonBossHp(DungeonDef dungeon, int memberCount)
    {
        var hp = (long)(dungeon.BossPower * Math.Max(1.0, dungeon.SkillPowerBonus));
        for (var i = 2; i <= Math.Max(1, memberCount); i++)
            hp = (long)(hp * 1.15);
        return Math.Max(1, hp);
    }

    private async Task<(bool Ok, string Reply)> StartScriptedDungeonFightAsync(
        string leaderWxId,
        PartyEntity? party,
        string sceneName,
        string bossName,
        int bossLevel,
        long bossPower,
        string bossSkillName,
        double bossSkillPower,
        string flow,
        int? flowDungeonId,
        string? flowCampaignKey,
        int bossIndex,
        TimeSpan timeout,
        string bossLabel,
        string physique,
        string domain,
        string specialSoulSkill,
        CancellationToken ct)
    {
        var memberWxIds = party is null
            ? new List<string> { leaderWxId }
            : TeamHelper.ParseMembers(party)
                .Where(x => !x.StartsWith("baby:", StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        if (memberWxIds.Count == 0) return (false, "队伍没有可参战成员。");
        if (memberWxIds.Count > 3) return (false, "该玩法最多3人组队");
        foreach (var wx in memberWxIds)
            if (FindSession(wx) is not null)
                return (false, "队伍中有人正在战斗，无法开始。");

        var members = new List<PlayerEntity>();
        foreach (var wx in memberWxIds)
        {
            var mp = await db.Players.FirstOrDefaultAsync(x => x.WxId == wx, ct);
            if (mp is not null) members.Add(mp);
        }
        if (members.Count == 0) return (false, "队伍成员数据异常。");

        var isExpeditionDungeon = ExpeditionDungeonFlows.IsFlow(flow);
        var hp = bossPower;
        for (var i = 2; i <= members.Count; i++)
            hp = (long)(hp * 1.15);
        var bossHp = isExpeditionDungeon
            ? Math.Max(10000, (long)(bossPower * 9.56))
            : Math.Max(10000, hp * 4);
        var bossAtk = isExpeditionDungeon
            ? Math.Max(1000, bossPower / 5)
            : Math.Max(1000, bossPower / 8);
        var bossDef = isExpeditionDungeon
            ? Math.Max(800, bossPower / 5)
            : Math.Max(800, bossPower / 12);
        var session = new CombatSession
        {
            WxId = leaderWxId,
            Mode = CombatMode.Dungeon,
            PartyId = party?.Id,
            ParticipantWxIds = memberWxIds,
            EnemyName = bossName,
            EnemyHp = bossHp,
            EnemyMaxHp = bossHp,
            EnemyAtk = bossAtk,
            EnemyDef = bossDef,
            BossSkillName = bossSkillName,
            BossSkillPower = Math.Max(1.0, bossSkillPower),
            BossSpecialSoulSkill = specialSoulSkill,
            FightEndsAt = DateTimeOffset.UtcNow.Add(timeout),
            Flow = flow,
            FlowDungeonId = flowDungeonId,
            FlowCampaignKey = flowCampaignKey,
            BossIndex = bossIndex
        };
        ExpeditionDungeonDef? expDef = null;
        if (isExpeditionDungeon && flowDungeonId is int fid)
        {
            var list = string.Equals(flow, ExpeditionDungeonFlows.Hard, StringComparison.Ordinal)
                ? config.ExpeditionDungeons.HardDungeons
                : config.ExpeditionDungeons.Dungeons;
            expDef = list.FirstOrDefault(x => x.Id == fid);
            if (expDef is not null)
            {
                var hardTier = string.Equals(flow, ExpeditionDungeonFlows.Hard, StringComparison.Ordinal);
                expDef = ExpeditionDungeonDefaults.Enrich(ExpeditionDungeonDefaults.Clone(expDef), hardTier);
            }
            ExpeditionDungeonCombatEngine.InitSession(session, expDef);
        }

        if (isExpeditionDungeon)
        {
            var leader = members.FirstOrDefault(m => m.WxId == leaderWxId);
            if (leader is not null)
            {
                var st = ExpeditionDungeonStateHelper.Load(leader);
                var hardTier = string.Equals(flow, ExpeditionDungeonFlows.Hard, StringComparison.Ordinal);
                var tier = ExpeditionDungeonStateHelper.GetTier(st, hardTier);
                if (tier.Active?.FightStartedAtUnix > 0)
                    session.ExpeditionFightStartedAt = DateTimeOffset.FromUnixTimeSeconds(tier.Active.FightStartedAtUnix);
            }
            session.ExpeditionFightStartedAt ??= DateTimeOffset.UtcNow;
        }

        foreach (var member in members)
        {
            var c = CreateDungeonCombatant(member);
            if (isExpeditionDungeon)
                ExpeditionDungeonCombatEngine.LoadCombatantDomain(c, member, config);
            session.Team[member.WxId] = c;
        }
        foreach (var wx in memberWxIds)
            Sessions[wx] = session;

        var physiqueLine = string.IsNullOrWhiteSpace(physique) ? "" : $"\n💪体质：{physique}";
        var domainLine = string.IsNullOrWhiteSpace(domain)
            ? ""
            : isExpeditionDungeon
                ? $"\n🌀领域：{domain}2级（魂技下回合生效）"
                : $"\n🌀领域：{domain}";
        var specialLine = string.IsNullOrWhiteSpace(specialSoulSkill) ? "" : $"\n🚀特殊魂技：{specialSoulSkill}";
        var powerText = isExpeditionDungeon
            ? ExpeditionDungeonService.FormatCombatPowerW(bossPower)
            : bossPower.ToString();
        var playerDomainLines = isExpeditionDungeon
            ? string.Join("\n", members.Select(m => $"🌀【{m.NickName ?? m.WxId}】领域：{ResolveExpeditionPlayerDomainLabel(m)}（本回合生效）"))
            : "";
        var domainBlock = string.IsNullOrWhiteSpace(playerDomainLines) ? "" : $"\n{playerDomainLines}\n";
        return (true, $"""
            这是一个开阔的战场，仿佛预示着即将到来的决战
            ================
            👹{bossLabel}：{bossName}
            👏战斗力：{powerText}
            {physiqueLine}{domainLine}{specialLine}
            🧚‍♂等级：{bossLevel}
            🩸生命：{session.EnemyHp}
            🗡攻击：{session.EnemyAtk}
            🛡防御：{session.EnemyDef}
            🎯命中：{bossLevel * 22}
            💨闪避：{bossLevel * 22}
            💢暴击：{bossLevel * 22}
            🪙韧性：{bossLevel * 22}
            ================{domainBlock}
            @我 A/技能名字 开始战斗
            """);
    }

    private string ResolvePlayerDomainLabel(PlayerEntity p)
    {
        var state = ConstitutionStateHelper.Load(p);
        if (!state.DomainEnabled) return "未开启";
        var def = ConstitutionStateHelper.GetActiveDef(p, config);
        if (def is null || string.IsNullOrWhiteSpace(def.DomainName)) return "无";
        return $"{def.DomainName}{state.DomainLevel}级";
    }

    private string ResolveExpeditionPlayerDomainLabel(PlayerEntity p)
    {
        var state = ConstitutionStateHelper.Load(p);
        if (!state.DomainEnabled) return "未开启";
        var def = ConstitutionStateHelper.GetActiveDef(p, config);
        if (def is null || string.IsNullOrWhiteSpace(def.DomainName)) return "无";
        var level = Math.Max(2, state.DomainLevel);
        return $"{def.DomainName}{level}级";
    }

    private DungeonCombatant CreateDungeonCombatant(PlayerEntity p)
    {
        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        var mp = Math.Max(500, snap.MaxHp / 10);
        var soul = Math.Max(300, p.Insight / 10 + snap.Level * 3L + snap.Crit + snap.Resilience);
        return new DungeonCombatant
        {
            WxId = p.WxId,
            Name = p.NickName ?? $"UID{p.Id}",
            Hp = snap.MaxHp,
            MaxHp = snap.MaxHp,
            Mp = mp,
            MaxMp = mp,
            Soul = soul,
            MaxSoul = soul
        };
    }

    private static void RemoveSession(CombatSession session)
    {
        if (session.ParticipantWxIds.Count > 0)
        {
            foreach (var wx in session.ParticipantWxIds)
                Sessions.TryRemove(wx, out _);
            return;
        }
        Sessions.TryRemove(session.WxId, out _);
    }

    private static SpiritualCombatContext? BuildSpiritualContext(
        PlayerEntity attacker,
        PlayerEntity? defenderPlayer,
        bool domainActive,
        GameConfigStore config)
    {
        if (!config.IsSpiritualRootGameplayActive) return null;
        var domain = DomainCombatResolver.Resolve(attacker, config);
        var domainMult = domainActive ? DomainCombatResolver.DamageOutMultiplier(domain) : 1.0;
        return new SpiritualCombatContext(
            SpiritualCombatRootIds.Resolve(attacker),
            defenderPlayer is not null ? SpiritualCombatRootIds.Resolve(defenderPlayer) : null,
            domainMult);
    }

    private interface ICombatFlowStrategy
    {
        bool RequireAllAliveMembersActBeforeBossCounter { get; }
        string? ValidateActor(CombatSession session, PlayerEntity actor, DungeonCombatant combatant);
    }

    private sealed class NormalCombatFlowStrategy : ICombatFlowStrategy
    {
        public bool RequireAllAliveMembersActBeforeBossCounter => false;

        public string? ValidateActor(CombatSession session, PlayerEntity actor, DungeonCombatant combatant)
            => string.Equals(session.WxId, actor.WxId, StringComparison.OrdinalIgnoreCase)
                ? null
                : "普通副本由队长操作，队员当前无需出手。";
    }

    private sealed class TeamCombatFlowStrategy : ICombatFlowStrategy
    {
        public bool RequireAllAliveMembersActBeforeBossCounter => true;

        public string? ValidateActor(CombatSession session, PlayerEntity actor, DungeonCombatant combatant)
            => combatant.HasActedThisRound ? "你本回合已出手，等待其余队友准备。" : null;
    }
}
