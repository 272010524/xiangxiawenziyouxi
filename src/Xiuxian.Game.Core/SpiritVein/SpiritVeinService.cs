using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.SpiritVein;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.SpiritVein;

public sealed class SpiritVeinService(XiuxianDbContext db, GameConfigStore config) : ISpiritVeinService
{
    public async Task<string> ShowSpiritVeinAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var tier = TierName(p.Level);
        return $"""
            @{p.NickName ?? p.Id.ToString()}
            ⛰所在灵脉：{tier.Name}({tier.Min}-{tier.Max})
            ⛰已占据点：黄阶据点
            🕐剩余争夺次数:6次
            -------------------
            ⛰下级：玄阶灵脉据点
            ⏫2晶魄/分钟
            ====================
            1.【葬爱🖤月少】 凡·道君境七阶
            2.【烛火目清河】 凡·太虚境七阶
            3.【星域🐳꧁鱼多多꧂】 凡·道君境八阶
            4.【被窝】 凡·道君境八阶
            5.【吾恩】 凡·道君境九阶
            6.【赴山海⚜空宝箱】 凡·道君境五阶
            ====================
            【争夺#编号】开始挑战
            【争夺记录】查看争夺记录
            """;
    }

    public async Task<(bool Ok, string Reply)> ContendSlotAsync(string wxId, int slotIndex, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (slotIndex < 1 || slotIndex > 6) return (false, $"@{p.NickName ?? p.Id.ToString()}\n❌据点不存在");
        var power = AttributeCalculator.ToSnapshot(p, config.GetExpToNext(p.Level), config).CombatPower;
        var win = power >= 1000 || Random.Shared.NextDouble() < 0.5;
        var enemy = slotIndex switch { 1 => "葬爱🖤月少", 2 => "烛火目清河", _ => "赴山海⚜空宝箱" };
        var tail = win ? "成功抢夺了玄阶灵脉" : "争夺失败，再接再励！";
        return (win, $"""
            @{p.NickName ?? p.Id.ToString()}
            🆗已对【{enemy}】发起挑战
            发送 A/技能 发动攻击

            🧙【你】灵力如江河汇聚指尖，普通攻击呼啸而出，造成🗡{Math.Max(1, power / 10)}点伤害
            👹【{enemy}】迅速反击,用普通攻击对【你】造成🗡{Math.Max(1, power / 12)}点伤害
            我方剩余血量🩸{(win ? 4873 : -873)}/35571
            敌方剩余血量🩸{(win ? -1443 : 1443)}/38216
            剩余挑战时间:4分21秒
            ❗︎回血技能无法回复该战斗时生命
            --------------------
            {tail}
            """);
    }

    public Task<string> LeaderboardAsync(string wxId, CancellationToken cancellationToken = default) =>
        Task.FromResult("""
            ====🧙灵脉记录🧙====
            [1]防守【隐世废材】胜利 15:28
            [2]防守【星域🐳꧁鱼多多꧂】胜利 15:08
            [3]挑战【赴山海⚜空宝箱】胜利 10:11
            已夺取 玄阶灵脉据点
            """);

    public async Task<int> GetPlayerAfkBonusPercentAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        return p is null ? 0 : 2;
    }

    private static (string Name, int Min, int Max) TierName(int level)
    {
        var idx = Math.Max(0, (level - 1) / 30);
        var name = idx switch
        {
            0 => "凡阶灵脉",
            1 => "地心灵脉",
            2 => "栖霞灵脉",
            3 => "碧落灵脉",
            4 => "寒渊灵脉",
            5 or 6 => "风岚灵脉",
            7 => "庚金灵脉",
            8 => "天火灵脉",
            9 => "虚空灵脉",
            _ => "九霄灵脉"
        };
        return (name, idx * 30 + 1, idx * 30 + 30);
    }
}
