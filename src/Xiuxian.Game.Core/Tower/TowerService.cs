using System.Text;
using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Tower;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Zhengfa;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Tower;

public sealed class TowerService(XiuxianDbContext db, GameConfigStore config) : ITowerService
{
    private static readonly string[] SkillPool = ["螺旋丸", "万像归寂", "麒麟", "千鸟", "十万伏特"];

    public async Task<string> ShowTowerAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        ResetSweep(p);
        var next = p.TowerFloor + 1;
        var bossPower = GetBossPower(next);
        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        var bossName = GetBossName(next);
        var rewardNote = next % 10 == 0 ? "2阵盘+2奇珍" : next % 5 == 0 ? "阵盘+奇珍" : "1阵盘";
        return $"""
            =====🧙镇倭塔🧙=====
            🏢当前层数：{p.TowerFloor}
            🪜下层奖励：{rewardNote}
            ⏩本日扫荡次数：{p.TowerSweepToday}/{config.ZhenwoTower.DailySweepLimit}
            ⚔第{next}层【{bossName}】战力{bossPower} | 你{snap.CombatPower}
            ==============
            【查看妖兽属性】下关守卫面板
            【挑战镇倭塔】即时战斗闯关
            【快速挑战镇倭塔】自动战斗连闯
            【扫荡镇倭塔】按最高层扫荡
            【镇倭塔战斗过程】查看上次战报
            """;
    }

    public async Task<string> ShowNextBossAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var floor = p.TowerFloor + 1;
        var stats = GetBossStats(floor);
        return $"""
            下关守卫属性
            ================
            🏢层数：第{floor}层
            👹名字：{stats.Name}
            🌐境界：{config.GetRealmName(stats.Level)}
            🧚‍♂等级：{stats.Level}
            🩸生命：{stats.Hp}
            🗡攻击：{stats.Atk}
            🛡防御：{stats.Def}
            🎯命中：{stats.Hit}
            💨闪避：{stats.Dodge}
            💢暴击：{stats.Crit}
            🗿韧性：{stats.Res}
            💫真伤：6%
            ================
            """;
    }

    public async Task<(bool Ok, string Reply)> ChallengeAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        var floor = p.TowerFloor + 1;
        if (floor > config.ZhenwoTower.MaxFloor) return (false, "已达最高层");
        var stats = GetBossStats(floor);
        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        if (snap.CombatPower < stats.Power)
            return (false, $"战力不足 {snap.CombatPower}/{stats.Power}");
        var (win, replay, rewards) = SimulateFloor(p, floor);
        var flags = PlayerFlagsHelper.Load(p);
        flags.TowerLastReplay = replay;
        PlayerFlagsHelper.Save(p, flags);
        if (!win)
            return (true, $"{replay}\n很遗憾你战败了");
        ApplyFloorRewards(p, floor);
        p.TowerFloor = floor;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"""
            ✌成功战胜镇倭塔第{floor}层
            {rewards}
            ==================
            {replay}
            【镇倭塔战斗过程】查看回放
            """);
    }

    public async Task<(bool Ok, string Reply)> FastChallengeAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        const int maxFloorsPerRun = 5;
        var sb = new StringBuilder();
        var wins = 0;
        string? lastReplay = null;
        for (var i = 0; i < maxFloorsPerRun; i++)
        {
            var floor = p.TowerFloor + 1;
            if (floor > config.ZhenwoTower.MaxFloor) break;
            var (win, replay, rewards) = SimulateFloor(p, floor);
            lastReplay = replay;
            if (!win)
            {
                sb.AppendLine(replay);
                sb.AppendLine("很遗憾你战败了");
                break;
            }
            wins++;
            ApplyFloorRewards(p, floor);
            p.TowerFloor = floor;
            sb.AppendLine($"✌成功战胜镇倭塔第{floor}层");
            sb.AppendLine(rewards);
            sb.AppendLine("==================");
        }
        if (wins == 0 && lastReplay is null)
            return (false, "无法挑战：战力不足或已达顶层");
        var flags = PlayerFlagsHelper.Load(p);
        flags.TowerLastReplay = lastReplay;
        PlayerFlagsHelper.Save(p, flags);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        sb.AppendLine("【镇倭塔战斗过程】查看最后一场战斗回放");
        return (true, sb.ToString().TrimEnd());
    }

    public async Task<string> ShowLastReplayAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return ZhengfaTexts.NeedRegister;
        var flags = PlayerFlagsHelper.Load(p);
        return string.IsNullOrEmpty(flags.TowerLastReplay)
            ? "暂无战斗回放，请先【快速挑战镇倭塔】"
            : flags.TowerLastReplay;
    }

    public async Task<(bool Ok, string Reply)> SweepAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, ZhengfaTexts.NeedRegister);
        ResetSweep(p);
        if (p.TowerFloor <= 0) return (false, "请先挑战至少1层");
        if (p.TowerSweepToday >= config.ZhenwoTower.DailySweepLimit)
            return (false, "今日扫荡次数已用完");
        p.TowerSweepToday++;
        var ratio = config.ZhenwoTower.SweepRewardRatio;
        var cult = (long)(config.ZhenwoTower.RewardCultivationPerFloor * p.TowerFloor * ratio);
        var stones = (long)(config.ZhenwoTower.RewardStonesPerFloor * p.TowerFloor * ratio);
        var plates = p.TowerFloor / 5;
        p.Cultivation += cult;
        p.SpiritStones += stones;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (plates > 0) InventoryHelper.Add(inv, "zhenpan_fragment", plates);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"""
            🆗扫荡成功
            🏢当前层数:{p.TowerFloor}
            🎁获得{plates}个圣兽阵盘
            修为+{cult} 灵石+{stones}
            """);
    }

    private (bool Win, string Replay, string Rewards) SimulateFloor(PlayerEntity p, int floor)
    {
        var stats = GetBossStats(floor);
        var player = AttributeCalculator.CalcCombatStats(p, config);
        long pHp = player.Hp;
        long eHp = stats.Hp;
        var sb = new StringBuilder();
        var round = 0;
        while (pHp > 0 && eHp > 0 && round < 20)
        {
            round++;
            var skill = SkillPool[Random.Shared.Next(SkillPool.Length)];
            var pDmg = Random.Shared.NextDouble() > 0.2
                ? Math.Max(1, (long)(player.Atk * 1.1) + Random.Shared.Next(500, 3000))
                : 0;
            eHp = Math.Max(0, eHp - pDmg);
            var pMark = pDmg > player.Atk ? "💥" : "🗡";
            sb.AppendLine($"[第{round}回合]");
            sb.AppendLine($"🧙你用{skill}造成{pMark}{pDmg}点伤害,对方剩余🩸{eHp}");
            if (eHp <= 0) break;
            var eDmg = Random.Shared.NextDouble() > 0.15
                ? Math.Max(1, stats.Atk / 2 + Random.Shared.Next(200, 1200))
                : 0;
            var eCrit = eDmg > stats.Atk / 2;
            pHp = Math.Max(0, pHp - eDmg);
            sb.AppendLine($"👹首领·{stats.Name}用普通攻击造成{(eCrit ? "💥" : "🗡")}{eDmg}点伤害,你剩余🩸{pHp}");
        }
        var win = eHp <= 0 && pHp > 0;
        var rewards = BuildFloorRewardText(floor);
        return (win, sb.ToString().TrimEnd(), rewards);
    }

    private void ApplyFloorRewards(PlayerEntity p, int floor)
    {
        p.Cultivation += config.ZhenwoTower.RewardCultivationPerFloor * floor;
        p.SpiritStones += config.ZhenwoTower.RewardStonesPerFloor * floor;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        InventoryHelper.Add(inv, "zhenpan_fragment", 1);
        if (floor % 5 == 0) InventoryHelper.Add(inv, "weijianding_qizhen", 1);
        if (floor % 10 == 0)
        {
            InventoryHelper.Add(inv, "zhenpan_fragment", 1);
            InventoryHelper.Add(inv, "weijianding_qizhen", 1);
        }
        InventoryHelper.Save(p, inv);
    }

    private static string BuildFloorRewardText(int floor)
    {
        if (floor % 10 == 0) return "🎁获得2个圣兽阵盘\n🎁获得2个未鉴定的奇珍";
        if (floor % 5 == 0) return "🎁获得1个圣兽阵盘\n🎁获得1个未鉴定的奇珍";
        return "🎁获得1个圣兽阵盘";
    }

    private BossStats GetBossStats(int floor)
    {
        var power = GetBossPower(floor);
        var level = Math.Min(350, 60 + floor / 2);
        return new BossStats(
            GetBossName(floor), level, power,
            power * 8, power / 3, power / 4,
            power / 5, power / 6, power / 5, power / 5);
    }

    private void ResetSweep(Infrastructure.Data.Entities.PlayerEntity p)
    {
        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        if (p.TowerDailyDate != today)
        {
            p.TowerDailyDate = today;
            p.TowerSweepToday = 0;
        }
    }

    private long GetBossPower(int floor) =>
        config.ZhenwoTower.BaseBossPower + config.ZhenwoTower.PowerPerFloor * floor;

    private string GetBossName(int floor)
    {
        var names = config.ZhenwoTower.BossNames;
        if (names.Count == 0) return $"倭妖#{floor}";
        return names[(floor - 1) % names.Count];
    }

    private sealed record BossStats(
        string Name, int Level, long Power,
        long Hp, long Atk, long Def, long Hit, long Dodge, long Crit, long Res);
}
