using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Combat;
using Xiuxian.Game.Abstractions.Players;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.MapBoss;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Pvp;
using Xiuxian.Game.Core.RunRing;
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

        var skill = ResolveSkillForSession(session, cmd);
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

        var stats = AttributeCalculator.CalcCombatStats(p, config);
        var turn = CombatTurnResolver.Resolve(stats.Atk, session.EnemyAtk, skill, profile);
        var dmg = turn.DamageDealt;
        var isCrit = turn.IsCrit;

        var isChallengerSide = attackerWxId == session.WxId;
        if (session.Mode == CombatMode.Duel)
        {
            if (isChallengerSide) session.EnemyHp = Math.Max(0, session.EnemyHp - dmg);
            else session.PlayerHp = Math.Max(0, session.PlayerHp - dmg);
        }
        else
            session.EnemyHp = Math.Max(0, session.EnemyHp - dmg);

        if (session.Mode != CombatMode.Duel)
            session.PlayerHp = Math.Max(0, session.PlayerHp - turn.DamageTaken);
        if (skill is not null)
            session.PlayerMp = Math.Max(0, session.PlayerMp - profile.SkillMpCost);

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
            p.Cultivation += session.RewardCult;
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
            p.Cultivation += cult;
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
        if (session is null || !Sessions.TryRemove(session.WxId, out _))
            return Task.FromResult((false, "当前不在战斗中"));
        return Task.FromResult((true, "已退出战斗。"));
    }

    private CombatSkillHit? ResolveSkillForSession(CombatSession session, string cmd)
    {
        var p = db.Players.AsNoTracking().FirstOrDefault(x => x.WxId == session.WxId);
        if (p is null && session.OpponentWxId is not null)
            p = db.Players.AsNoTracking().FirstOrDefault(x => x.WxId == session.OpponentWxId);
        return p is null ? null : CombatSkillResolver.Resolve(p, cmd, config);
    }

    private sealed class CombatSession
    {
        public string WxId { get; set; } = "";
        public CombatMode Mode { get; set; }
        public int MapId { get; set; }
        public string? OpponentWxId { get; set; }
        public long? OpponentPlayerId { get; set; }
        public bool TargetWasRedName { get; set; }
        public long BetCrystals { get; set; }
        public long EnemyMp { get; set; }
        public long EnemyMaxMp { get; set; }
        public long PlayerHp { get; set; }
        public long PlayerMaxHp { get; set; }
        public long PlayerMp { get; set; }
        public long PlayerMaxMp { get; set; }
        public long EnemyHp { get; set; }
        public long EnemyMaxHp { get; set; }
        public long EnemyAtk { get; set; }
        public long EnemyDef { get; set; }
        public string EnemyName { get; set; } = "";
        public string? OpponentName { get; set; }
        public long OpponentPower { get; set; }
        public long RewardCult { get; set; }
        public long RewardStones { get; set; }
        public DateTimeOffset? FightEndsAt { get; set; }
        public DateTimeOffset LastCommandAt { get; set; } = DateTimeOffset.MinValue;
        public DateTimeOffset LastBasicAttackAt { get; set; } = DateTimeOffset.MinValue;
        public Dictionary<string, DateTimeOffset> SkillCooldowns { get; } = new();
        public int RunRingMobLevel { get; set; }
    }
}
