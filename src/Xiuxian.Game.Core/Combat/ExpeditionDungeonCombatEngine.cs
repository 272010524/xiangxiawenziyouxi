using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Constitution;
using Xiuxian.Game.Core.Domain;
using Xiuxian.Game.Core.ExpeditionDungeons;
using Xiuxian.Game.Core.SpiritualRoot;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Combat;

/// <summary>征伐副本组队战斗：BOSS 魂技、石化/致盲、领域（镜花水月等）、回合预告。</summary>
internal static class ExpeditionDungeonCombatEngine
{
    internal const string DomainMirrorFlower = "镜花水月";
    internal const int DomainSoulUpkeepPerRound = 80;
    internal const int PetrifyDurationRounds = 3;

    internal static bool IsActive(string? flow) => ExpeditionDungeonFlows.IsFlow(flow);

    internal static void InitSession(CombatSession session, ExpeditionDungeonDef? dungeon)
    {
        session.BossSkillRotationIndex = 0;
        session.MirrorFlowerBossNullifyThisRound = false;
        if (dungeon?.BossSkillRotation is { Count: > 0 })
            session.PlannedBossSkill = dungeon.BossSkillRotation[0];
    }

    internal static void LoadCombatantDomain(DungeonCombatant c, PlayerEntity p, GameConfigStore config)
    {
        var state = ConstitutionStateHelper.Load(p);
        c.DomainActive = state.DomainEnabled && state.DomainLevel >= 1;
        c.DomainKey = state.DomainKey ?? "";
        c.DomainName = DomainCombatResolver.ResolveDisplayName(c.DomainKey, config);
    }

    /// <summary>玩家出手阶段（征伐副本）。</summary>
    internal static string ResolvePlayerAction(
        CombatSession session,
        DungeonCombatant me,
        PlayerEntity p,
        CombatSkillHit? skill,
        CombatEngagementProfile profile,
        GameConfigStore config)
    {
        var lines = new List<string>();
        TickDebuffsAtRoundStart(me);

        if (me.PetrifyRoundsLeft > 0)
        {
            me.HasActedThisRound = true;
            me.LastPrepLabel = me.PetrifyRoundsLeft == 1 ? "石化中，下回合可正常攻击！" : $"石化中，剩余{me.PetrifyRoundsLeft}回合！";
            lines.Add($"【{me.Name}】{me.LastPrepLabel}");
            return string.Join("\n", lines);
        }

        var soulLine = TryConsumeDomainSoul(me, config);
        if (soulLine is not null)
            lines.Add(soulLine);

        if (me.BlindRoundsLeft > 0)
        {
            me.HasActedThisRound = true;
            var skillName = skill?.Name ?? "绝对零度";
            lines.Add($"【{me.Name}】对【{session.EnemyName}】使出{skillName}，致盲攻击无效化");
            me.BlindRoundsLeft = Math.Max(0, me.BlindRoundsLeft - 1);
            return string.Join("\n", lines);
        }

        if (me.DodgeNextPlayerAttack)
        {
            me.HasActedThisRound = true;
            lines.Add($"【{me.Name}】对【{session.EnemyName}】使出{skill?.Name ?? "攻击"}，攻击被闪避");
            me.DodgeNextPlayerAttack = false;
            return string.Join("\n", lines);
        }

        var domain = DomainCombatResolver.Resolve(p, config);
        if (DomainCombatResolver.ShouldNullifyBossCounter(domain))
        {
            session.MirrorFlowerBossNullifyThisRound = true;
            lines.Add($"🌀【{domain.DisplayName}】领域生效，敌方本回合攻击无效化。");
        }

        var isDefense = skill?.Key == "defend";
        if (isDefense)
        {
            me.DefendingThisRound = true;
            me.LastPrepLabel = "准备释放防御";
            lines.Add($"【{me.Name}】准备释放防御");
            me.HasActedThisRound = true;
            return string.Join("\n", lines);
        }

        var stats = AttributeCalculator.CalcCombatStats(p, config);
        var domainMult = DomainCombatResolver.DamageOutMultiplier(domain)
                         * DomainCombatResolver.LiudaoGrowthMultiplier(me);
        var spiritualCtx = config.IsSpiritualRootGameplayActive
            ? new SpiritualCombatContext(
                SpiritualCombatRootIds.Resolve(p),
                DefenderRootId: null,
                domainMult)
            : null;
        var turn = CombatTurnResolver.Resolve(
            stats.Atk, session.EnemyAtk, skill, profile, config, spiritualCtx);
        var dealt = DomainCombatResolver.ApplyOutgoingDamage(turn.DamageDealt, domain);
        DomainCombatResolver.OnPlayerAttack(me, domain);
        var drain = DomainCombatResolver.DrainOnHit(domain, session.EnemyHp);
        if (drain is > 0)
        {
            session.EnemyHp = Math.Max(0, session.EnemyHp - drain.Value);
            lines.Add($"🌀【{domain.DisplayName}】吸取敌方当前生命{drain.Value}");
        }
        if (config.IsSpiritualRootGameplayActive && skill is not null && skill.SpiritCost > 0)
        {
            var mp = me.Mp;
            SpiritualCombatResourceGate.ConsumeSpirit(ref mp, skill);
            me.Mp = mp;
        }
        session.EnemyHp = Math.Max(0, session.EnemyHp - dealt);
        var actionName = skill?.Name ?? "普通攻击";
        var crit = turn.IsCrit;
        me.LastPrepLabel = $"准备释放{actionName}";
        lines.Add($"【{me.Name}】对【{session.EnemyName}】使出{actionName}造成{(crit ? "💥" : "🗡")}{dealt}伤害");
        TimeSpaceCombatPassives.SnapshotCombatant(session, me);
        me.HasActedThisRound = true;
        return string.Join("\n", lines);
    }

  internal static string TryMarkPetrifiedReady(DungeonCombatant me)
    {
        if (me.PetrifyRoundsLeft <= 0) return "";
        me.HasActedThisRound = true;
        me.LastPrepLabel = me.PetrifyRoundsLeft == 1 ? "石化中，下回合可正常攻击！" : $"石化中，剩余{me.PetrifyRoundsLeft}回合！";
        return $"@{me.Name}：你已被石化，{me.PetrifyRoundsLeft}回合后方可攻击";
    }

    internal static string BuildWaitingReply(CombatSession session)
    {
        var alive = session.Team.Values.Where(x => !x.Dead && x.Hp > 0).ToList();
        var statusLines = new List<string>();
        foreach (var c in alive)
        {
            if (c.PetrifyRoundsLeft > 0 && !c.HasActedThisRound)
                statusLines.Add($"【{c.Name}】石化中（请 BOSS#A 确认准备）");
            else if (!c.HasActedThisRound)
                statusLines.Add($"【{c.Name}】未准备技能");
            else if (!string.IsNullOrWhiteSpace(c.LastPrepLabel))
                statusLines.Add($"【{c.Name}】{c.LastPrepLabel}");
            else
                statusLines.Add($"【{c.Name}】已出手");
        }

        return $"""
            {string.Join("\n", session.TurnActions)}
            ---------------------
            {string.Join("\n", statusLines)}
            ❗全员（存活）出手后，BOSS才会反击
            """;
    }

    internal static bool AllAliveReady(CombatSession session) =>
        session.Team.Values
            .Where(x => !x.Dead && x.Hp > 0)
            .All(x => x.HasActedThisRound);

    internal static async Task<(List<string> CounterLines, string? NextWarn)> ResolveBossPhaseAsync(
        CombatSession session,
        ExpeditionDungeonDef? dungeon,
        CombatEngagementProfile profile,
        GameConfigStore config,
        Func<CombatSession, DungeonCombatant, string, double, CombatEngagementProfile, List<string>, CancellationToken, Task> appendHit,
        CancellationToken ct)
    {
        var counterLines = new List<string>();
        string? nextWarn = null;

        if (session.MirrorFlowerBossNullifyThisRound)
        {
            var alive = session.Team.Values.Where(x => !x.Dead && x.Hp > 0).ToList();
            var plan = session.PlannedBossSkill;
            var skillName = plan?.Name ?? "攻击";
            foreach (var t in alive)
                counterLines.Add($"【{session.EnemyName}】对【{t.Name}】发动【{skillName}】由于镜花水月领域生效，攻击无效化。");
            session.MirrorFlowerBossNullifyThisRound = false;
        }
        else
        {
            await ExecutePlannedBossSkillAsync(session, dungeon, profile, config, appendHit, counterLines, ct);
        }

        foreach (var m in session.Team.Values.Where(x => !x.Dead && x.Hp > 0))
            TickDebuffsEndOfRound(m);

        var curseDomain = session.Team.Values
            .FirstOrDefault(x => x.DomainActive && x.DomainKey == "zhouzhu_huixiang");
        if (curseDomain is not null)
            DomainCombatResolver.TickCurseMark(session, curseDomain.DomainKey);

        PlanNextBossTurn(session, dungeon, out nextWarn);
        return (counterLines, nextWarn);
    }

    private static async Task ExecutePlannedBossSkillAsync(
        CombatSession session,
        ExpeditionDungeonDef? dungeon,
        CombatEngagementProfile profile,
        GameConfigStore config,
        Func<CombatSession, DungeonCombatant, string, double, CombatEngagementProfile, List<string>, CancellationToken, Task> appendHit,
        List<string> counterLines,
        CancellationToken ct)
    {
        var plan = session.PlannedBossSkill;
        if (plan is null)
        {
            var target = session.Team.Values.FirstOrDefault(x => !x.Dead && x.Hp > 0);
            if (target is not null)
                await appendHit(session, target, "普通攻击", 1.0, profile, counterLines, ct);
            return;
        }

        var alive = session.Team.Values.Where(x => !x.Dead && x.Hp > 0).ToList();
        switch (plan.Type)
        {
            case ExpeditionBossSkillTypes.SingleDebuff:
            {
                var target = PickTarget(session, plan, alive);
                if (target is null) break;
                if (target.PetrifyRoundsLeft > 0 || target.BlindRoundsLeft > 0) break;
                var dmg = ApplyBossDamage(session, target, plan.PowerScale, profile);
                ApplyBossDebuff(target, plan);
                counterLines.Add($"【{session.EnemyName}】对【{target.Name}】发动【{plan.Name}】造成🗡{dmg}伤害，该玩家被石化，{PetrifyDurationRounds}回合内无法攻击。");
                break;
            }
            case ExpeditionBossSkillTypes.MultiAttack:
            {
                foreach (var t in alive)
                {
                    if (t.PetrifyRoundsLeft > 0) continue;
                    if (TryNullifyByImmunity(t, plan.Name, counterLines, session)) continue;
                    await appendHit(session, t, plan.Name, plan.PowerScale, profile, counterLines, ct);
                    if (counterLines.Count > 0)
                        MaybeApplyCharmDebuff(t, plan, counterLines, session);
                }
                break;
            }
            case ExpeditionBossSkillTypes.MultiAttackExtraHp:
            {
                foreach (var t in alive)
                {
                    if (t.PetrifyRoundsLeft > 0) continue;
                    if (TryNullifyByImmunity(t, plan.Name, counterLines, session)) continue;
                    var dmg = ApplyBossDamage(session, t, plan.PowerScale, profile);
                    var extra = Math.Max(1, t.MaxHp * plan.ExtraMaxHpLossPercent / 100);
                    t.Hp = Math.Max(0, t.Hp - extra);
                    if (t.Hp <= 0) t.Dead = true;
                    counterLines.Add($"【{session.EnemyName}】对【{t.Name}】发动【{plan.Name}】造成🗡{dmg}伤害。\n🔯心相乐舞生效，额外造成{plan.ExtraMaxHpLossPercent}%最大血量损失。");
                    if (Random.Shared.NextDouble() < 0.35)
                        t.BlindRoundsLeft = Math.Max(t.BlindRoundsLeft, 1);
                }
                break;
            }
            default:
            {
                var target = PickTarget(session, plan, alive) ?? alive.FirstOrDefault();
                if (target is not null)
                    await appendHit(session, target, "普通攻击", 1.0, profile, counterLines, ct);
                break;
            }
        }

        AdvanceRotation(session, dungeon);
    }

    private static void ApplyBossDebuff(DungeonCombatant target, ExpeditionBossSkillPlan plan)
    {
        if (plan.Debuff == ExpeditionBossDebuffs.Petrify)
            target.PetrifyRoundsLeft = PetrifyDurationRounds;
    }

    private static void MaybeApplyCharmDebuff(
        DungeonCombatant target,
        ExpeditionBossSkillPlan plan,
        List<string> counterLines,
        CombatSession session)
    {
        if (target.PetrifyRoundsLeft > 0 || target.BlindRoundsLeft > 0) return;
        if (Random.Shared.NextDouble() < 0.25)
        {
            target.DodgeNextPlayerAttack = true;
            var idx = counterLines.Count - 1;
            if (idx >= 0)
                counterLines[idx] += "\n🔯领域魂技生肖，该玩家下回合攻击百分百被闪避。";
        }
    }

    private static bool TryNullifyByImmunity(
        DungeonCombatant target,
        string skillName,
        List<string> counterLines,
        CombatSession session)
    {
        if (target.PetrifyRoundsLeft <= 0 && target.BlindRoundsLeft <= 0) return false;
        return true;
    }

    private static DungeonCombatant? PickTarget(
        CombatSession session,
        ExpeditionBossSkillPlan plan,
        List<DungeonCombatant> alive)
    {
        if (!string.IsNullOrWhiteSpace(session.PendingBossTargetWxId)
            && session.Team.TryGetValue(session.PendingBossTargetWxId, out var marked)
            && !marked.Dead && marked.Hp > 0)
        {
            session.PendingBossTargetWxId = null;
            return marked;
        }
        var eligible = alive.Where(x => x.PetrifyRoundsLeft <= 0 && x.BlindRoundsLeft <= 0).ToList();
        if (eligible.Count == 0) return alive.Count > 0 ? alive[Random.Shared.Next(alive.Count)] : null;
        return eligible[Random.Shared.Next(eligible.Count)];
    }

    private static void PlanNextBossTurn(CombatSession session, ExpeditionDungeonDef? dungeon, out string? nextWarn)
    {
        nextWarn = null;
        if (dungeon?.BossSkillRotation is not { Count: > 0 } rotation)
        {
            if (session.DungeonRound >= 2)
            {
                var t = session.Team.Values.Where(x => !x.Dead && x.Hp > 0).ToList();
                if (t.Count > 0)
                {
                    var mark = t[Random.Shared.Next(t.Count)];
                    session.PendingBossTargetWxId = mark.WxId;
                    var sn = session.BossSpecialSoulSkill ?? session.BossSkillName;
                    nextWarn = $"\n‼下回合将对【{mark.Name}】发动【{sn}】";
                }
            }
            return;
        }

        if (session.DungeonRound < 2) return;

        var nextIndex = session.BossSkillRotationIndex % rotation.Count;
        var next = rotation[nextIndex];
        session.PlannedBossSkill = next;

        if (next.Type == ExpeditionBossSkillTypes.SingleDebuff)
        {
            var candidates = session.Team.Values.Where(x => !x.Dead && x.Hp > 0 && x.PetrifyRoundsLeft <= 0).ToList();
            if (candidates.Count > 0)
            {
                var mark = candidates[Random.Shared.Next(candidates.Count)];
                session.PendingBossTargetWxId = mark.WxId;
                nextWarn = $"\n‼下回合将对【{mark.Name}】发动【{next.Name}】";
            }
        }
        else if (next.Type is ExpeditionBossSkillTypes.MultiAttack or ExpeditionBossSkillTypes.MultiAttackExtraHp)
        {
            var names = session.Team.Values.Where(x => !x.Dead && x.Hp > 0).Select(x => $"【{x.Name}】");
            nextWarn = $"\n‼下回合将对{string.Join("，", names)}发动【{next.Name}】";
        }
        else
        {
            var candidates = session.Team.Values.Where(x => !x.Dead && x.Hp > 0).ToList();
            if (candidates.Count > 0)
            {
                var mark = candidates[Random.Shared.Next(candidates.Count)];
                session.PendingBossTargetWxId = mark.WxId;
                nextWarn = $"\n‼下回合将对【{mark.Name}】发动平A";
            }
        }
    }

    private static void AdvanceRotation(CombatSession session, ExpeditionDungeonDef? dungeon)
    {
        if (dungeon?.BossSkillRotation is not { Count: > 0 }) return;
        session.BossSkillRotationIndex = (session.BossSkillRotationIndex + 1) % dungeon.BossSkillRotation.Count;
        session.PlannedBossSkill = dungeon.BossSkillRotation[session.BossSkillRotationIndex];
    }

    private static string? TryConsumeDomainSoul(DungeonCombatant me, GameConfigStore? config = null)
    {
        if (!me.DomainActive) return null;
        if (config?.IsSpiritualRootGameplayActive == true)
        {
            var soul = (int)me.Soul;
            var active = me.DomainActive;
            var line = SpiritualCombatResourceGate.TryConsumeDomainSoul(
                ref soul, ref active, domainLevel: 2, config);
            me.Soul = soul;
            me.DomainActive = active;
            return line;
        }

        if (me.Soul < DomainSoulUpkeepPerRound)
        {
            me.DomainActive = false;
            return "🔮魂力不足，领域自动关闭";
        }

        me.Soul = Math.Max(0, me.Soul - DomainSoulUpkeepPerRound);
        return null;
    }

    private static void TickDebuffsAtRoundStart(DungeonCombatant me) { }

    private static void TickDebuffsEndOfRound(DungeonCombatant me)
    {
        if (me.PetrifyRoundsLeft > 0)
            me.PetrifyRoundsLeft--;
        if (me.BlindRoundsLeft > 0)
            me.BlindRoundsLeft = Math.Max(0, me.BlindRoundsLeft - 1);
    }

    private static long ApplyBossDamage(
        CombatSession session,
        DungeonCombatant target,
        double powerScale,
        CombatEngagementProfile profile)
    {
        var baseTaken = Math.Max(1, session.EnemyAtk / 2 + Random.Shared.Next(profile.CounterDamageMin, profile.CounterDamageMax + 1));
        var scaledTaken = Math.Max(1, (long)(baseTaken * powerScale));
        if (target.DefendingThisRound)
            scaledTaken = Math.Max(1, scaledTaken * 2 / 3);
        target.Hp = Math.Max(0, target.Hp - scaledTaken);
        if (target.Hp <= 0) target.Dead = true;
        return scaledTaken;
    }
}
