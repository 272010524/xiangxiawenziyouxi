using Microsoft.EntityFrameworkCore;
using Xiuxian.Game.Abstractions.Cave;
using Xiuxian.Game.Content;
using Xiuxian.Game.Abstractions.SpiritVein;
using Xiuxian.Infrastructure.Data;

namespace Xiuxian.Game.Core.Cave;

public sealed class CaveService(
    XiuxianDbContext db,
    GameConfigStore config,
    ISpiritVeinService spiritVein) : ICaveService
{
    public async Task<string> ShowCaveAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.AsNoTracking().FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return "请先【注册】";
        var veinBonus = await spiritVein.GetPlayerAfkBonusPercentAsync(wxId, cancellationToken);
        var (cultMul, insightMul) = CaveBonusHelper.GetDazuoMultipliers(p, config, veinBonus);
        var stage = GetArrayStageName(p.SpiritArrayLevel);
        return $"""
            ====🏠我的洞府🏠====
            🏠洞府等级：{p.CaveLevel}/{config.Cave.MaxCaveLevel}
            🌀灵阵：{stage}（Lv.{p.SpiritArrayLevel}/{config.Cave.MaxSpiritArrayLevel}）
            📈打坐加成：修为+{(int)((cultMul - 1) * 100)}% 感悟+{(int)((insightMul - 1) * 100)}%
            ⛰灵脉挂机加成：+{veinBonus}%
            =================
            【打坐】【升级洞府】【升级灵阵】【种植】
            Lv.11+【查看专精】【技能】 Lv.91+【查看体质】【灵脉争夺】
            """;
    }

    public async Task<(bool Ok, string Reply)> UpgradeCaveAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.CaveLevel >= config.Cave.MaxCaveLevel)
            return (false, "洞府已达最高等级");
        var costStone = config.Cave.UpgradeCaveBaseStones * p.CaveLevel;
        var costCrystal = config.Cave.UpgradeCaveCrystalPerLevel * p.CaveLevel;
        if (p.SpiritStones < costStone) return (false, $"需要灵石×{costStone}");
        if (p.SpiritCrystals < costCrystal) return (false, $"需要灵晶×{costCrystal}");
        p.SpiritStones -= costStone;
        p.SpiritCrystals -= costCrystal;
        p.CaveLevel++;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return (true, $"🏠洞府升至 Lv.{p.CaveLevel}（-{costStone}灵石，-{costCrystal}灵晶）");
    }

    public async Task<(bool Ok, string Reply)> UpgradeSpiritArrayAsync(string wxId, CancellationToken cancellationToken = default)
    {
        var p = await db.Players.FirstOrDefaultAsync(x => x.WxId == wxId, cancellationToken);
        if (p is null) return (false, "请先【注册】");
        if (p.SpiritArrayLevel >= config.Cave.MaxSpiritArrayLevel)
            return (false, "灵阵已达最高等级");
        var costStone = config.Cave.UpgradeArrayBaseStones * p.SpiritArrayLevel;
        var costCrystal = config.Cave.UpgradeArrayCrystalPerLevel * p.SpiritArrayLevel;
        if (p.SpiritStones < costStone) return (false, $"需要灵石×{costStone}");
        if (p.SpiritCrystals < costCrystal) return (false, $"需要灵晶×{costCrystal}");
        p.SpiritStones -= costStone;
        p.SpiritCrystals -= costCrystal;
        p.SpiritArrayLevel++;
        p.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        var stage = GetArrayStageName(p.SpiritArrayLevel);
        return (true, $"🌀灵阵升至 {stage} Lv.{p.SpiritArrayLevel}");
    }

    private static string GetArrayStageName(int level) => level switch
    {
        <= 4 => "一阶·聚灵阵",
        <= 8 => "二阶·化元阵",
        <= 12 => "三阶·凝魄阵",
        <= 16 => "四阶·通天阵",
        _ => "五阶·混元阵"
    };
}
