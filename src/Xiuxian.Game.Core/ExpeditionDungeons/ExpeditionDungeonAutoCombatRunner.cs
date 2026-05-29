using System.Text;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Constitution;
using Xiuxian.Game.Core.Specialization;
using Xiuxian.Game.Core.SpiritRoot;
using Xiuxian.Game.Core.Team;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.ExpeditionDungeons;

/// <summary>征伐副本全自动推演（一次回复完整战报，队员无需逐条出手）。</summary>
internal sealed class ExpeditionDungeonAutoCombatRunner
{
    private const int MaxRounds = 40;
    private static readonly CombatSkillHit DefenseSkill = new("defend", "防御", 0);

    internal static async Task<(bool Win, string Replay)> SimulateAsync(
        XiuxianDbContext db,
        GameConfigStore config,
        PartyEntity party,
        ExpeditionDungeonDef dungeon,
        long bossPower,
        bool hard,
        CancellationToken ct)
    {
        dungeon = ExpeditionDungeonDefaults.Enrich(ExpeditionDungeonDefaults.Clone(dungeon), hard);
        var memberWxIds = TeamHelper.ParseMembers(party)
            .Where(x => !x.StartsWith("baby:", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(3)
            .ToList();
        if (memberWxIds.Count == 0) return (false, "队伍没有可参战成员。");

        var players = new List<PlayerEntity>();
        foreach (var wx in memberWxIds)
        {
            var mp = await db.Players.FirstOrDefaultAsync(x => x.WxId == wx, ct);
            if (mp is not null) players.Add(mp);
        }
        if (players.Count == 0) return (false, "队伍成员数据异常。");

        var session = BuildSession(config, party, dungeon, bossPower, hard, memberWxIds, players);
        ExpeditionDungeonCombatEngine.InitSession(session, dungeon);

        var sb = new StringBuilder();
        sb.AppendLine(BuildFightIntro(session, dungeon, bossPower, players, config));
        sb.AppendLine("⚔以下为自动推演战报（队员无需单独发送技能指令）");
        sb.AppendLine();

        var profile = CombatEngagementProfile.For(CombatMode.Dungeon);
        var win = false;

        for (var i = 0; i < MaxRounds && session.EnemyHp > 0; i++)
        {
            if (session.Team.Values.All(x => x.Dead || x.Hp <= 0))
                break;

            session.TurnActions.Clear();
            foreach (var p in players)
            {
                if (!session.Team.TryGetValue(p.WxId, out var c) || c.Dead || c.Hp <= 0)
                    continue;
                c.HasActedThisRound = false;
                c.DefendingThisRound = false;
                var skill = c.PetrifyRoundsLeft > 0 ? null : PickBestSkill(p, config);
                var line = ExpeditionDungeonCombatEngine.ResolvePlayerAction(session, c, p, skill, profile, config);
                session.TurnActions.Add(line);
                if (session.EnemyHp <= 0)
                {
                    win = true;
                    break;
                }
            }

            if (session.EnemyHp <= 0)
            {
                win = true;
                break;
            }

            session.DungeonRound++;
            var (counterLines, nextWarn) = await ExpeditionDungeonCombatEngine.ResolveBossPhaseAsync(
                session,
                dungeon,
                profile,
                config,
                SyncAppendBossHit,
                ct);

            foreach (var c in session.Team.Values.Where(x => !x.Dead && x.Hp > 0))
            {
                c.HasActedThisRound = false;
                c.DefendingThisRound = false;
                c.LastPrepLabel = null;
            }

            sb.AppendLine($"[第{session.DungeonRound}回合]");
            sb.AppendLine(string.Join("\n", session.TurnActions));
            sb.AppendLine("---------------------");
            sb.AppendLine(string.Join("\n", counterLines));
            sb.AppendLine("---------------------");
            sb.AppendLine(string.Join("\n", session.Team.Values.Select(x => $"{x.Name}:🩸{Math.Max(0, x.Hp)}/{x.MaxHp}")));
            sb.AppendLine($"boss剩余血量🩸{session.EnemyHp}/{session.EnemyMaxHp}");
            if (!string.IsNullOrWhiteSpace(nextWarn))
                sb.AppendLine(nextWarn.TrimStart());
            sb.AppendLine();

            if (session.Team.Values.All(x => x.Dead || x.Hp <= 0))
                break;
            if (session.EnemyHp <= 0)
            {
                win = true;
                break;
            }
        }

        if (win || session.EnemyHp <= 0)
            sb.AppendLine($"🏆成功击败【{session.EnemyName}】！");
        else
            sb.AppendLine("☠全员阵亡，副本挑战失败。");

        return (win || session.EnemyHp <= 0, sb.ToString().TrimEnd());
    }

    private static Task SyncAppendBossHit(
        CombatSession session,
        DungeonCombatant target,
        string bossSkillName,
        double powerScale,
        CombatEngagementProfile profile,
        List<string> counterLines,
        CancellationToken ct)
    {
        if (Random.Shared.NextDouble() < Math.Clamp(0.03 + (target.DefendingThisRound ? 0.08 : 0), 0.03, 0.28))
        {
            counterLines.Add($"【{session.EnemyName}】对【{target.Name}】使出{bossSkillName}，被闪避");
            return Task.CompletedTask;
        }

        var baseTaken = Math.Max(1, session.EnemyAtk / 2 + Random.Shared.Next(profile.CounterDamageMin, profile.CounterDamageMax + 1));
        var scaledTaken = Math.Max(1, (long)(baseTaken * powerScale));
        if (target.DefendingThisRound)
            scaledTaken = Math.Max(1, scaledTaken * 2 / 3);
        var extra = powerScale > 1.2 ? Math.Max(0, scaledTaken / 10) : 0;
        target.Hp = Math.Max(0, target.Hp - scaledTaken - extra);
        if (target.Hp <= 0) target.Dead = true;
        counterLines.Add($"【{session.EnemyName}】对【{target.Name}】使出{bossSkillName}造成🗡{scaledTaken}伤害{(extra > 0 ? $",💔额外伤害{extra}" : "")}");
        return Task.CompletedTask;
    }

    private static CombatSession BuildSession(
        GameConfigStore config,
        PartyEntity party,
        ExpeditionDungeonDef dungeon,
        long bossPower,
        bool hard,
        List<string> memberWxIds,
        List<PlayerEntity> players)
    {
        var hp = bossPower;
        for (var i = 2; i <= players.Count; i++)
            hp = (long)(hp * 1.15);
        var bossHp = Math.Max(10000, (long)(bossPower * 9.56));

        var session = new CombatSession
        {
            WxId = party.LeaderWxId,
            Mode = CombatMode.Dungeon,
            PartyId = party.Id,
            ParticipantWxIds = memberWxIds,
            EnemyName = dungeon.BossName,
            EnemyHp = bossHp,
            EnemyMaxHp = bossHp,
            EnemyAtk = Math.Max(1000, bossPower / 5),
            EnemyDef = Math.Max(800, bossPower / 5),
            BossSkillName = dungeon.Skills.FirstOrDefault() ?? "神魔乱舞",
            BossSkillPower = dungeon.SkillPowerBonus <= 0 ? 1.25 : dungeon.SkillPowerBonus,
            BossSpecialSoulSkill = dungeon.SpecialSoulSkill,
            FightEndsAt = DateTimeOffset.UtcNow.AddMinutes(60),
            Flow = ExpeditionDungeonFlows.ForTier(hard),
            FlowDungeonId = dungeon.Id
        };

        foreach (var p in players)
        {
            var c = CreateCombatant(p, config);
            ExpeditionDungeonCombatEngine.LoadCombatantDomain(c, p, config);
            session.Team[p.WxId] = c;
        }

        return session;
    }

    private static DungeonCombatant CreateCombatant(PlayerEntity p, GameConfigStore config)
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

    private static string BuildFightIntro(
        CombatSession session,
        ExpeditionDungeonDef dungeon,
        long bossPower,
        List<PlayerEntity> players,
        GameConfigStore config)
    {
        var physiqueLine = string.IsNullOrWhiteSpace(dungeon.Physique) ? "" : $"\n💪体质：{dungeon.Physique}";
        var domainLine = string.IsNullOrWhiteSpace(dungeon.Domain) ? "" : $"\n🌀领域：{dungeon.Domain}";
        var specialLine = string.IsNullOrWhiteSpace(dungeon.SpecialSoulSkill) ? "" : $"\n🚀特殊魂技：{dungeon.SpecialSoulSkill}";
        var playerDomains = string.Join("\n", players.Select(m =>
        {
            var st = ConstitutionStateHelper.Load(m);
            var def = ConstitutionStateHelper.GetActiveDef(m, config);
            var label = !st.DomainEnabled ? "未开启" : def?.DomainName is { Length: > 0 } n ? $"{n}{st.DomainLevel}级" : "无";
            return $"🌀【{m.NickName ?? m.WxId}】领域：{label}";
        }));

        return $"""
            这是一个开阔的战场，仿佛预示着即将到来的决战
            ================
            👹BOSS：{dungeon.BossName}
            👏战斗力：{ExpeditionDungeonService.FormatCombatPowerW(bossPower)}
            {physiqueLine}{domainLine}{specialLine}
            🧚‍♂等级：{dungeon.BossLevel}
            🩸生命：{session.EnemyHp}
            🗡攻击：{session.EnemyAtk}
            🛡防御：{session.EnemyDef}
            ================
            {playerDomains}
            """;
    }

    private static CombatSkillHit? PickBestSkill(PlayerEntity p, GameConfigStore config)
    {
        var levels = SkillStateHelper.LoadLevels(p);
        if (!string.IsNullOrWhiteSpace(p.SpecializationKey))
        {
            var sk = config.Specialization.Skills
                .Where(s => s.Spec == p.SpecializationKey && levels.GetValueOrDefault(s.Key) > 0)
                .OrderByDescending(s => levels[s.Key])
                .FirstOrDefault();
            if (sk is not null)
                return new CombatSkillHit(sk.Key, sk.Name, 1.2 + levels[sk.Key] * 0.05);
        }

        var rootSt = SpiritRootStateHelper.Load(p);
        if (rootSt.WuxingElement is not null)
        {
            var sk = config.SpiritRoots.WuxingSkills
                .Where(s => s.Element == rootSt.WuxingElement && rootSt.WuxingSkillLevels.GetValueOrDefault(s.Key) > 0)
                .OrderByDescending(s => rootSt.WuxingSkillLevels[s.Key])
                .FirstOrDefault();
            if (sk is not null)
                return new CombatSkillHit(sk.Key, sk.Name, 1.1);
        }

        return null;
    }

}
