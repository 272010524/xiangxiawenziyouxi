using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.WeChat;
using Xiuxian.Game.Abstractions.World;
using Xiuxian.Game.Abstractions.Messages;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Cooldown;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Bot;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.World;

public sealed class WorldBossService(
    XiuxianDbContext db,
    GameConfigStore config,
    WorldBossStateStore store,
    ICooldownService cooldown,
    BotSettingsStore botSettings,
    IWeChatSender sender) : IWorldBossService
{
    public Task<string> ShowStatusAsync(CancellationToken ct = default)
    {
        var boss = store.Get();
        if (boss is null || boss.Hp <= 0)
        {
            return Task.FromResult("""
                =====🌍世界征伐·暂无敌首🌍=====
                诸域平静，下一尊魔将降临前可先【历练】积蓄修为。
                【讨伐世界BOSS】世界首领刷新后可合力斩之
                ==================
                """);
        }
        var pct = boss.MaxHp > 0 ? (int)((boss.MaxHp - boss.Hp) * 100 / boss.MaxHp) : 0;
        var hit = string.IsNullOrEmpty(boss.LastHitNick) ? "尚无征伐者出手" : $"最近一击：{boss.LastHitNick}";
        return Task.FromResult($"""
            =====🌍世界征伐·敌首降临🌍=====
            👹{boss.Name}
            {boss.Flavor}
            🩸剩余生命：{boss.Hp}/{boss.MaxHp}（已削{pct}%）
            {hit}
            ==================
            【讨伐世界BOSS】全服合力，5分钟可再出手
            """);
    }

    public async Task<(bool Ok, string Reply)> AttackAsync(string wxId, CancellationToken ct = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, ct);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var boss = store.Get();
        if (boss is null || boss.Hp <= 0)
            return (false, "世界敌首未降临，请稍后再来。");

        var remain = cooldown.GetRemaining(p, "worldBoss", config.WorldBoss.AttackCooldownSeconds);
        if (remain is { } r && r > TimeSpan.Zero)
            return (false, $"征伐冷却中，{(int)r.TotalSeconds}秒后可再【讨伐世界BOSS】");

        var (cdOk, cdErr) = cooldown.TryUse(p, "worldBoss", config.WorldBoss.AttackCooldownSeconds);
        if (!cdOk) return (false, cdErr ?? "冷却中");

        var stats = AttributeCalculator.CalcCombatStats(p, config);
        var dmg = Math.Max(1000, stats.Atk * 20 + Random.Shared.Next(5000, 25000));
        boss.Hp = Math.Max(0, boss.Hp - dmg);
        boss.LastHitWxId = wxId;
        boss.LastHitNick = p.NickName ?? "征伐者";
        store.Set(boss);

        var stones = dmg / 1_000_000 * config.WorldBoss.Rewards.StonesPerMillionDamage;
        if (stones > 0)
            p.SpiritStones += stones;

        if (boss.Hp <= 0)
        {
            p.Cultivation += config.WorldBoss.Rewards.CultPerKill;
            p.SpiritStones += config.WorldBoss.Rewards.StonesPerKill;
            var killMsg = $"""
                🎉【{boss.Name}】轰然崩碎，征伐令响彻【{ZhengfaTexts.ServerName}】服！
                你参与终击，修为+{config.WorldBoss.Rewards.CultPerKill} 灵石+{config.WorldBoss.Rewards.StonesPerKill}
                """;
            p.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            boss.Hp = 0;
            store.Set(boss);
            await BroadcastAsync(BuildKillReport(boss), ct);
            return (true, killMsg);
        }

        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return (true, $"""
            你催动征伐真意，战气贯入【{boss.Name}】躯壳，造成🗡{dmg}伤害！
            敌首剩余🩸{boss.Hp}/{boss.MaxHp}
            {(stones > 0 ? $"灵石+{stones}" : "")}
            """);
    }

    public async Task<bool> TickSpawnAsync(CancellationToken ct = default)
    {
        var cur = store.Get();
        var now = DateTimeOffset.UtcNow;
        if (cur is not null && cur.Hp > 0 &&
            (now - cur.SpawnedAt).TotalMinutes < config.WorldBoss.SpawnIntervalMinutes)
            return false;

        var list = config.WorldBoss.Bosses;
        if (list.Count == 0) return false;
        var pick = list[Random.Shared.Next(list.Count)];
        var runtime = new WorldBossRuntime
        {
            BossId = pick.Id,
            Name = pick.Name,
            Flavor = pick.Flavor,
            MaxHp = pick.Hp,
            Hp = pick.Hp,
            SpawnedAt = now
        };
        store.Set(runtime);
        await BroadcastAsync(BuildSpawnReport(runtime), ct);
        return true;
    }

    private static string BuildSpawnReport(WorldBossRuntime boss) => $"""
        📢【世界征伐战报】
        👹{boss.Name} 降临【{ZhengfaTexts.ServerName}】服！
        {boss.Flavor}
        🩸敌首生命：{boss.Hp}
        【世界BOSS】查看态势 【讨伐世界BOSS】合力斩之
        """;

    private static string BuildKillReport(WorldBossRuntime boss) => $"""
        📢【世界征伐战报】
        ⚔【{boss.Name}】已被征伐者击溃！
        硝烟暂散，【{ZhengfaTexts.ServerName}】服迎来片刻太平。
        下一尊敌首降临前，可继续【历练】积蓄战力。
        """;

    private async Task BroadcastAsync(string text, CancellationToken ct)
    {
        foreach (var room in botSettings.GetBoundChatRooms())
        {
            try
            {
                await sender.SendAsync(new OutboundMessage
                {
                    ChatId = room.Id,
                    Text = text
                }, ct);
            }
            catch
            {
                // 单群失败不阻断其他群
            }
        }
    }
}
