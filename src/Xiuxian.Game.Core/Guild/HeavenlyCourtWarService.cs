using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Combat;
using Xiuxian.Game.Abstractions.Guild;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Pvp;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Guild;

public sealed class HeavenlyCourtWarService(
    XiuxianDbContext db,
    GameConfigStore config,
    HeavenlyCourtStateStore stateStore,
    IRealtimeCombatService combat) : IHeavenlyCourtWarService, IHeavenlyCourtCombatService
{
    private const int AttackCooldownSeconds = 2;
    private const int SkillCooldownSeconds = 6;
    private static readonly ConcurrentDictionary<string, HeavenlyBossSession> BossSessions = new();

    private HeavenlyCourtConfigFile Cfg => config.HeavenlyCourt;

    public async Task<string> ShowMenuAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var st = stateStore.Load();
        EnsureWeek(st);
        var guildLine = "未入盟";
        var registered = false;
        if (p.GuildId is { } gid)
        {
            var g = await db.Guilds.AsNoTracking().FirstOrDefaultAsync(x => x.Id == gid, ct);
            guildLine = $"{g?.Name} Lv.{g?.Level}";
            registered = st.RegisteredGuildIds.Contains(gid);
        }
        var occ = st.OccupyingGuildId is { } og
            ? (await db.Guilds.AsNoTracking().FirstOrDefaultAsync(x => x.Id == og, ct))?.Name ?? "?"
            : "天庭";
        var window = GetBattleWindowText();
        return $"""
            =====🏛天庭战=====
            占领势力：【{occ}】
            本盟：{guildLine} {(registered ? "✅已报名" : "未报名")}
            开战：周六 {Cfg.BattleStartHour}:00 起 {Cfg.BattleDurationMinutes} 分钟
            重置：周六 {Cfg.ResetHour}:00 | 当前{window}
            报名：盟主【战争号角】/【报名天庭战】
            消耗：绑定天晶×{Cfg.RegisterCostBoundTianJing}，仙盟≥Lv.{Cfg.MinGuildLevel}
            战场：【攻占天庭】后 A/技能讨伐天庭神将
            【天庭攻击#UID】攻伐敌对修士（死亡CD{Cfg.DeathCooldownSeconds}秒）
            【天庭战榜】【仙盟战】（周赛季）
            """;
    }

    public async Task<(bool Ok, string Reply)> RegisterAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (p.GuildId is null) return (false, "请先加入仙盟");
        if (p.GuildRole is not "盟主") return (false, "仅盟主可购买战争号角报名");
        var guild = await db.Guilds.FirstOrDefaultAsync(g => g.Id == p.GuildId, ct);
        if (guild is null) return (false, "仙盟不存在");
        if (guild.Level < Cfg.MinGuildLevel)
            return (false, $"仙盟等级须≥{Cfg.MinGuildLevel}（当前{guild.Level}）");
        var st = stateStore.Load();
        EnsureWeek(st);
        if (st.RegisteredGuildIds.Contains(guild.Id))
            return (false, "本盟已报名本周天庭战");
        if (p.BoundTianJing < Cfg.RegisterCostBoundTianJing)
            return (false, $"绑定天晶不足，需要{Cfg.RegisterCostBoundTianJing}");
        p.BoundTianJing -= Cfg.RegisterCostBoundTianJing;
        st.RegisteredGuildIds.Add(guild.Id);
        stateStore.Save(st);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"📯【{guild.Name}】已吹响战争号角，报名天庭战！周六{Cfg.BattleStartHour}:00 发【攻占天庭】");
    }

    public async Task<(bool Ok, string Reply)> EnterBattleAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        if (p.GuildId is null) return (false, "请先加入仙盟");
        var st = stateStore.Load();
        EnsureWeek(st);
        if (!st.BattleOpen) return (false, $"天庭战场未开放（{GetBattleWindowText()}）");
        if (!st.RegisteredGuildIds.Contains(p.GuildId.Value))
            return (false, "本盟未报名，盟主需【战争号角】");
        if (IsPlayerDead(st, wxId))
            return (false, $"阵亡休整中，{DeathRemainSec(st, wxId)}秒后可再战");

        InitBossIfNeeded(st);
        var boss = GetCurrentBoss(st);
        if (boss is null) return (false, "天庭神将已全部击退，等待结算");

        var flags = PlayerFlagsHelper.Load(p);
        flags.HeavenlyBattleActive = true;
        PlayerFlagsHelper.Save(p, flags);

        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        BossSessions[wxId] = new HeavenlyBossSession
        {
            WxId = wxId,
            GuildId = p.GuildId.Value,
            PlayerAtk = snap.Attack,
            PlayerMaxHp = snap.MaxHp,
            PlayerHp = snap.MaxHp,
            LastAttackAt = DateTimeOffset.MinValue
        };

        return (true, $"""
            🏛攻入天庭战场！
            👹当前：{boss.Name}
            🩸神将气血：{st.BossHpRemaining:N0}/{boss.Hp:N0}
            @我 发 A 或技能名讨伐（{AttackCooldownSeconds}秒/击）
            【天庭攻击#UID】可攻伐其他修士
            """);
    }

    public async Task<(bool Ok, string Reply)> AttackPlayerAsync(string wxId, long targetUid, CancellationToken ct = default)
    {
        var st = stateStore.Load();
        if (!st.BattleOpen) return (false, "战场未开放");
        var flags = PlayerFlagsHelper.Load(await RequirePlayer(wxId, ct) ?? throw new InvalidOperationException());
        if (!flags.HeavenlyBattleActive) return (false, "请先【攻占天庭】");
        if (IsPlayerDead(st, wxId)) return (false, "阵亡冷却中");

        var target = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.Id == targetUid, ct);
        if (target is null) return (false, "目标不存在");
        var tFlags = PlayerFlagsHelper.Load(target);
        if (!tFlags.HeavenlyBattleActive) return (false, "对方不在天庭战场");

        var (ok, reply) = await combat.StartRaidFightAsync(wxId, targetUid, ct);
        if (!ok) return (false, reply);

        var attacker = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        var victim = await db.Players.FirstOrDefaultAsync(x => x.Id == targetUid, ct);
        if (attacker is null || victim is null) return (true, reply);

        if (reply.Contains("胜利") || reply.Contains("击杀"))
        {
            var chance = GetHeavenlyLootChance(st, wxId);
            if (Random.Shared.NextDouble() < chance)
            {
                var (_, drop) = PvpLootHelper.ApplyKillLoot(attacker, victim, victim.RedName > 0);
                reply += $"\n{drop}（天庭战掉落率{(int)(chance * 100)}%）";
            }
            else
            {
                PvpLootHelper.RecordEnemy(victim, attacker);
            }
            MarkDead(st, victim.WxId);
            await db.SaveChangesAsync(ct);
        }
        else if (reply.Contains("战败") || reply.Contains("败"))
        {
            MarkDead(st, wxId);
            stateStore.Save(st);
        }

        return (true, reply);
    }

    public async Task<string> ShowDamageBoardAsync(string wxId, CancellationToken ct = default)
    {
        var st = stateStore.Load();
        EnsureWeek(st);
        if (st.GuildDamage.Count == 0)
            return "=====天庭战榜=====\n暂无伤害记录";
        var guilds = await db.Guilds.AsNoTracking().ToListAsync(ct);
        var gLines = st.GuildDamage.OrderByDescending(kv => kv.Value).Take(10)
            .Select((kv, i) =>
            {
                var g = guilds.FirstOrDefault(x => x.Id == kv.Key);
                return $"{i + 1}.【{g?.Name ?? kv.Key.ToString()}】总伤害 {kv.Value:N0}";
            });
        var pLines = st.PlayerDamage.OrderByDescending(kv => kv.Value).Take(8)
            .Select((kv, i) => $"{i + 1}.UID? {kv.Key[..Math.Min(6, kv.Key.Length)]}… {kv.Value:N0}");
        return $"=====天庭战榜=====\n仙盟伤害\n{string.Join("\n", gLines)}\n个人TOP\n{string.Join("\n", pLines)}";
    }

    public Task<bool> IsInCombatAsync(string wxId, CancellationToken ct = default) =>
        Task.FromResult(BossSessions.ContainsKey(wxId));

    public async Task<(bool Handled, string? Reply)> TryHandleCombatInputAsync(string wxId, string input, CancellationToken ct = default)
    {
        if (!BossSessions.TryGetValue(wxId, out var session))
            return (false, null);
        var st = stateStore.Load();
        if (!st.BattleOpen) { BossSessions.TryRemove(wxId, out _); return (false, null); }
        if (IsPlayerDead(st, wxId)) return (true, $"阵亡中，{DeathRemainSec(st, wxId)}秒后可再战");

        var cmd = input.Trim();
        if (!cmd.Equals("A", StringComparison.OrdinalIgnoreCase) && !cmd.Equals("a", StringComparison.OrdinalIgnoreCase) &&
            !cmd.Equals("普攻", StringComparison.OrdinalIgnoreCase))
            return (true, "天庭讨伐请发 A 或普攻");

        var now = DateTimeOffset.UtcNow;
        if ((now - session.LastAttackAt).TotalSeconds < AttackCooldownSeconds)
            return (true, "攻击冷却中");

        var boss = GetCurrentBoss(st);
        if (boss is null) return (true, "神将已尽灭，等待天庭归属结算");

        session.LastAttackAt = now;
        var dmg = Math.Max(1000, session.PlayerAtk + Random.Shared.Next(500, 2000));
        st.BossHpRemaining = Math.Max(0, st.BossHpRemaining - dmg);
        st.PlayerDamage[wxId] = st.PlayerDamage.GetValueOrDefault(wxId) + dmg;
        st.GuildDamage[session.GuildId] = st.GuildDamage.GetValueOrDefault(session.GuildId) + dmg;

        string tail;
        if (st.BossHpRemaining <= 0)
        {
            st.DefeatedBossIndices.Add(st.CurrentBossIndex);
            var loot = RollBossTreasure();
            var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
            if (p is not null && loot is not null)
            {
                var inv = InventoryHelper.Parse(p.InventoryJson);
                InventoryHelper.Add(inv, loot, 1);
                InventoryHelper.Save(p, inv);
                p.UpdatedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync(ct);
            }
            AdvanceBoss(st);
            tail = loot is null
                ? $"\n💀{boss.Name} 已灭！进入下一神将"
                : $"\n💀{boss.Name} 已灭！幸存修士获得【{config.GetItemName(loot)}】";
            var next = GetCurrentBoss(st);
            if (next is not null)
                tail += $"\n👹下一尊：{next.Name} 气血{st.BossHpRemaining:N0}";
            else
                tail += "\n🏛天庭守军全灭，等待最高伤害仙盟入主！";
        }
        else
            tail = $"\n👹{boss.Name} 剩余{st.BossHpRemaining:N0}";

        stateStore.Save(st);
        return (true, $"⚔你对{boss.Name}造成{dmg:N0}伤害{tail}");
    }

    public async Task ProcessTickAsync(CancellationToken ct = default)
    {
        var st = stateStore.Load();
        EnsureWeek(st);
        var now = BeijingNow();

        if (now.DayOfWeek == (DayOfWeek)Cfg.ResetDayOfWeek && now.Hour == Cfg.ResetHour &&
            (st.LastResetAt is null || st.LastResetAt.Value.Date < now.Date))
        {
            ResetBattleState(st);
            st.LastResetAt = now;
            stateStore.Save(st);
            return;
        }

        if (now.DayOfWeek == (DayOfWeek)Cfg.BattleDayOfWeek && now.Hour == Cfg.BattleStartHour && !st.BattleOpen)
        {
            if (st.RegisteredGuildIds.Count > 0)
            {
                st.BattleOpen = true;
                st.BattleStartedAt = now;
                st.BattleEndsAt = now.AddMinutes(Cfg.BattleDurationMinutes);
                InitBossIfNeeded(st);
                stateStore.Save(st);
            }
            return;
        }

        if (st.BattleOpen && st.BattleEndsAt is { } end && now >= end)
            await EndBattleAsync(st, ct);
    }

    private async Task EndBattleAsync(HeavenlyCourtWarState st, CancellationToken ct)
    {
        st.BattleOpen = false;
        BossSessions.Clear();
        long? winnerId = null;
        if (st.GuildDamage.Count > 0)
            winnerId = st.GuildDamage.OrderByDescending(kv => kv.Value).First().Key;

        if (winnerId is { } gid)
        {
            st.OccupyingGuildId = gid;
            st.OccupyingUntil = DateTimeOffset.UtcNow.AddDays(7);
            var guild = await db.Guilds.FirstOrDefaultAsync(g => g.Id == gid, ct);
            st.LastWinnerGuildName = guild?.Name;
            var members = await db.Players.Where(p => p.GuildId == gid).ToListAsync(ct);
            var share = Math.Max(1, Cfg.OccupierTaxCrystalPool * Cfg.OccupierTaxSharePct / 100 / Math.Max(1, members.Count));
            foreach (var m in members)
            {
                m.Cultivation += Cfg.MemberCultivationReward;
                m.SpiritCrystals += share;
                m.UpdatedAt = DateTimeOffset.UtcNow;
                if (m.WxId == guild?.LeaderWxId)
                {
                    var flags = PlayerFlagsHelper.Load(m);
                    flags.HeavenlyTitleUntilUnix = DateTimeOffset.UtcNow.AddHours(Cfg.WinnerTitleHours).ToUnixTimeSeconds();
                    flags.HeavenlyTitleKey = Cfg.WinnerTitleKey;
                    PlayerFlagsHelper.Save(m, flags);
                }
            }
            await db.SaveChangesAsync(ct);
        }

        stateStore.Save(st);
    }

    private void ResetBattleState(HeavenlyCourtWarState st)
    {
        st.BattleOpen = false;
        st.BattleStartedAt = null;
        st.BattleEndsAt = null;
        st.CurrentBossIndex = 0;
        st.BossHpRemaining = 0;
        st.GuildDamage.Clear();
        st.PlayerDamage.Clear();
        st.PlayerDeathUntilUnix.Clear();
        st.DefeatedBossIndices.Clear();
        BossSessions.Clear();
    }

    private void EnsureWeek(HeavenlyCourtWarState st)
    {
        var key = GetWeekKey();
        if (st.WeekKey == key) return;
        st.WeekKey = key;
        st.RegisteredGuildIds.Clear();
        ResetBattleState(st);
    }

    private static string GetWeekKey()
    {
        var cn = BeijingNow();
        return $"{cn.Year}-W{System.Globalization.ISOWeek.GetWeekOfYear(cn.DateTime):D2}";
    }

    private static DateTimeOffset BeijingNow() => DateTimeOffset.UtcNow.AddHours(8);

    private string GetBattleWindowText()
    {
        var st = stateStore.Load();
        if (st.BattleOpen && st.BattleEndsAt is { } end)
            return $"🔥进行中，{Math.Max(0, (int)(end - BeijingNow()).TotalMinutes)}分钟后结束";
        return $"待战（周六{Cfg.BattleStartHour}:00）";
    }

    private void InitBossIfNeeded(HeavenlyCourtWarState st)
    {
        if (Cfg.Bosses.Count == 0) return;
        if (st.BossHpRemaining > 0) return;
        var idx = st.DefeatedBossIndices.Count;
        if (idx >= Cfg.Bosses.Count) return;
        st.CurrentBossIndex = idx;
        st.BossHpRemaining = Cfg.Bosses[idx].Hp;
    }

    private void AdvanceBoss(HeavenlyCourtWarState st)
    {
        st.CurrentBossIndex++;
        if (st.CurrentBossIndex < Cfg.Bosses.Count)
            st.BossHpRemaining = Cfg.Bosses[st.CurrentBossIndex].Hp;
        else
            st.BossHpRemaining = 0;
    }

    private HeavenlyBossDef? GetCurrentBoss(HeavenlyCourtWarState st) =>
        st.CurrentBossIndex < Cfg.Bosses.Count ? Cfg.Bosses[st.CurrentBossIndex] : null;

    private string? RollBossTreasure()
    {
        var pool = Cfg.BossTreasurePool;
        if (pool.Count == 0) return null;
        var total = pool.Sum(x => x.Weight);
        var roll = Random.Shared.Next(total);
        foreach (var e in pool)
        {
            roll -= e.Weight;
            if (roll < 0) return e.Item;
        }
        return pool[0].Item;
    }

    private double GetHeavenlyLootChance(HeavenlyCourtWarState st, string wxId)
    {
        if (st.PlayerDamage.Count == 0) return Cfg.LootChanceBase;
        var max = st.PlayerDamage.Values.Max();
        var mine = st.PlayerDamage.GetValueOrDefault(wxId);
        var ratio = max > 0 ? (double)mine / max : 0;
        return Math.Min(Cfg.LootChanceMax, Cfg.LootChanceBase + ratio * (Cfg.LootChanceMax - Cfg.LootChanceBase));
    }

    private void MarkDead(HeavenlyCourtWarState st, string wxId) =>
        st.PlayerDeathUntilUnix[wxId] = DateTimeOffset.UtcNow.AddSeconds(Cfg.DeathCooldownSeconds).ToUnixTimeSeconds();

    private static bool IsPlayerDead(HeavenlyCourtWarState st, string wxId) =>
        st.PlayerDeathUntilUnix.TryGetValue(wxId, out var until) && until > DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    private static int DeathRemainSec(HeavenlyCourtWarState st, string wxId)
    {
        if (!st.PlayerDeathUntilUnix.TryGetValue(wxId, out var until)) return 0;
        return (int)Math.Max(0, until - DateTimeOffset.UtcNow.ToUnixTimeSeconds());
    }

    private async Task<Infrastructure.Data.Entities.PlayerEntity?> RequirePlayer(string wxId, CancellationToken ct) =>
        await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);

    private sealed class HeavenlyBossSession
    {
        public required string WxId { get; init; }
        public long GuildId { get; init; }
        public long PlayerAtk { get; init; }
        public long PlayerHp { get; set; }
        public long PlayerMaxHp { get; init; }
        public DateTimeOffset LastAttackAt { get; set; }
    }
}
