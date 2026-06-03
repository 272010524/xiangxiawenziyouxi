using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Conquest;

public static class ConquestBeastPowerCalculator
{
    public static (long PlayerPower, long BeastPower) Calc(
        PlayerEntity p,
        int tokenLevel,
        ConquestBeastRulesConfigFile rules,
        GameConfigStore config)
    {
        var (hp, atk, def, hit, dodge, crit, res) = AttributeCalculator.CalcCombatStats(p, config);
        var playerPower = AttributeCalculator.CalcCombatPower(hp, atk, def, hit, dodge, crit, res)
                          + AttributeCalculator.GetGmCombatPowerBonus(p);
        var scale = rules.BeastScaling.BasePowerRatio
                    * (1.0 + Math.Max(0, tokenLevel - 1) * rules.BeastScaling.TokenLevelMultiplierPerLevel);
        var beastPower = Math.Max(1, (long)(playerPower * scale));
        return (playerPower, beastPower);
    }
}
