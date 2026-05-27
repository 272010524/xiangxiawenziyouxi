using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Cave;
using Xiuxian.Game.Abstractions.SpiritVein;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Cave;

public sealed class CaveService(
    XiuxianDbContext db,
    ISpiritVeinService spiritVein) : ICaveService
{
    public async Task<string> ShowCaveAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var veinBonus = await spiritVein.GetPlayerAfkBonusPercentAsync(wxId, cancellationToken);
        var plots = Math.Min(10, Math.Max(1, p.CaveLevel / 2 + 1));
        return $"""
            @{p.NickName ?? p.Id.ToString()}
            ====🏠我的洞府🏠====
            ⛰拥有灵脉：黄阶灵脉
            🧘‍♂挂机修为、感悟获取+{veinBonus}%
            🔄挑战次数：6次

            🏠洞府等级：{p.CaveLevel}
            🧘‍♀打坐感悟增加：{p.CaveLevel * 15 + 5}%
            🎓每小时技能熟练度：{p.CaveLevel * 15}
            💰升级需要灵晶：{CaveCost(p.CaveLevel)}

            🌀灵阵：{ArrayName(p.SpiritArrayLevel)}
            ⏱每分钟感悟增加：{p.SpiritArrayLevel * 5}
            💡挂机感悟收益增加：{p.SpiritArrayLevel * 2}%
            💰升级需要灵晶：{ArrayCost(p.SpiritArrayLevel)}

            🌾种植等级：{p.FarmLevel}
            🌱灵田数量：{plots}
            =================
            【灵脉争夺】每次整点增加2次
            【升级洞府】升级洞府等级
            【升级灵阵】升级灵阵品阶
            【打坐】进行打坐
            【@你的道侣 邀请打坐】与道侣一起进行双修
            """;
    }

    public async Task<(bool Ok, string Reply)> UpgradeCaveAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.CaveLevel >= 20) return (false, $"@{p.NickName ?? p.Id.ToString()}\n❌洞府已达最高等级");
        var cost = CaveCost(p.CaveLevel);
        if (p.SpiritCrystals < cost) return (false, $"@{p.NickName ?? p.Id.ToString()}\n❌需要灵晶{cost}");
        p.SpiritCrystals -= cost;
        p.CaveLevel++;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"@{p.NickName ?? p.Id.ToString()}\n🆗升级成功,当前洞府{p.CaveLevel}级,灵阵品阶上限+1");
    }

    public async Task<(bool Ok, string Reply)> UpgradeSpiritArrayAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.SpiritArrayLevel >= 20) return (false, $"@{p.NickName ?? p.Id.ToString()}\n❌灵阵已达最高等级");
        if (p.SpiritArrayLevel >= p.CaveLevel)
            return (false, $"@{p.NickName ?? p.Id.ToString()}\n❌洞府等级为{p.CaveLevel}，升级{p.SpiritArrayLevel + 1}级灵阵需要洞府等级{p.SpiritArrayLevel + 1}，洞府每升一级灵阵品阶+1");
        var cost = ArrayCost(p.SpiritArrayLevel);
        if (p.SpiritCrystals < cost) return (false, $"@{p.NickName ?? p.Id.ToString()}\n❌需要灵晶{cost}");
        p.SpiritCrystals -= cost;
        p.SpiritArrayLevel++;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"@{p.NickName ?? p.Id.ToString()}\n🌀灵阵升级成功,已经升级为【{ArrayName(p.SpiritArrayLevel)}】");
    }

    private static int CaveCost(int level) => 500 + level * level * 250;
    private static int ArrayCost(int level) => 250 + level * level * 150;
    private static string ArrayName(int level) => level switch
    {
        <= 4 => "一阶·聚灵阵",
        <= 8 => "二阶·化元阵",
        <= 12 => "三阶·凝魄阵",
        <= 16 => "四阶·通天阵",
        _ => "五阶灵枢·灵树阵"
    };
}
