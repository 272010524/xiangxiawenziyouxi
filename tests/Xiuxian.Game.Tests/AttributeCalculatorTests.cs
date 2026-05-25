using Xunit;
using Xiuxian.Game.Core.Combat;

namespace Xiuxian.Game.Tests;

public sealed class AttributeCalculatorTests
{
    [Fact]
    public void CalcCombatPower_KnownInputs_MatchesFormula()
    {
        const long hp = 1000, atk = 200, def = 150, hit = 50, dodge = 40, crit = 30, res = 20;
        var power = AttributeCalculator.CalcCombatPower(hp, atk, def, hit, dodge, crit, res);
        var expected = (long)((hp / 2.0 + atk + def) * 1.956)
                       + (long)((hit + dodge + crit + res) * 2.0 * 1.956);
        Assert.Equal(expected, power);
    }
}
