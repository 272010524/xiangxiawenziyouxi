using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Cave;

public static class CaveBonusHelper
{
    public static (double CultMul, double InsightMul) GetDazuoMultipliers(
        PlayerEntity p, GameConfigStore config, int veinAfkBonusPercent = 0) =>
        GetDazuoMultipliers(p.CaveLevel, p.SpiritArrayLevel, config, veinAfkBonusPercent);

    public static (double CultMul, double InsightMul) GetDazuoMultipliers(
        int caveLevel, int spiritArrayLevel, GameConfigStore config, int veinAfkBonusPercent = 0)
    {
        var c = config.Cave;
        var cult = 1.0 + caveLevel * c.CaveCultBonusPerLevel
                      + spiritArrayLevel * c.ArrayCultBonusPerLevel
                      + veinAfkBonusPercent / 100.0;
        var insight = 1.0 + caveLevel * c.CaveInsightBonusPerLevel
                         + spiritArrayLevel * c.ArrayInsightBonusPerLevel
                         + veinAfkBonusPercent / 100.0;
        return (cult, insight);
    }

    public static SpiritVeinTierDef? GetTierForLevel(GameConfigStore config, int level) =>
        config.SpiritVeins.Tiers.FirstOrDefault(t => level >= t.MinLevel && level <= t.MaxLevel);
}
