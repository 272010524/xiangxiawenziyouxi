using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Tower;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Tower;

public sealed class TowerService(XiuxianDbContext db, GameConfigStore config) : ITowerService
{
    public async Task<string> ShowTowerAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        ResetSweep(p);
        var next = p.TowerFloor + 1;
        var bossPower = GetBossPower(next);
        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        var bossName = GetBossName(next);
        return $"""
            =====🧙镇倭塔🧙=====
            🗼当前层数：{p.TowerFloor}
            ⚔下一层：第{next}层【{bossName}】战力{bossPower}
            💪你的战力：{snap.CombatPower}
            🔄今日扫荡：{p.TowerSweepToday}/{config.ZhenwoTower.DailySweepLimit}
            =================
            【挑战镇倭塔】闯关
            【扫荡镇倭塔】扫荡已通关层（{config.ZhenwoTower.SweepRewardRatio * 100}%收益）
            """;
    }

    public async Task<(bool Ok, string Reply)> ChallengeAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        var floor = p.TowerFloor + 1;
        if (floor > config.ZhenwoTower.MaxFloor) return (false, "已达最高层");
        var bossPower = GetBossPower(floor);
        var snap = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config);
        if (snap.CombatPower < bossPower)
            return (false, $"战力不足 {snap.CombatPower}/{bossPower}");
        p.TowerFloor = floor;
        var cult = config.ZhenwoTower.RewardCultivationPerFloor * floor;
        var stones = config.ZhenwoTower.RewardStonesPerFloor * floor;
        p.Cultivation += cult;
        p.SpiritStones += stones;
        var inv = InventoryHelper.Parse(p.InventoryJson);
        if (floor % 5 == 0)
            InventoryHelper.Add(inv, "zhenpan_fragment", 1);
        InventoryHelper.Save(p, inv);
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        var extra = floor % 5 == 0 ? " 阵盘碎片×1" : "";
        return (true, $"⚔通关第{floor}层【{GetBossName(floor)}】！修为+{cult} 灵石+{stones}{extra}");
    }

    public async Task<(bool Ok, string Reply)> SweepAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        ResetSweep(p);
        if (p.TowerFloor <= 0) return (false, "请先挑战至少1层");
        if (p.TowerSweepToday >= config.ZhenwoTower.DailySweepLimit)
            return (false, "今日扫荡次数已用完");
        p.TowerSweepToday++;
        var ratio = config.ZhenwoTower.SweepRewardRatio;
        var cult = (long)(config.ZhenwoTower.RewardCultivationPerFloor * p.TowerFloor * ratio);
        var stones = (long)(config.ZhenwoTower.RewardStonesPerFloor * p.TowerFloor * ratio);
        p.Cultivation += cult;
        p.SpiritStones += stones;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🔄扫荡第1-{p.TowerFloor}层，修为+{cult} 灵石+{stones}");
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
}
