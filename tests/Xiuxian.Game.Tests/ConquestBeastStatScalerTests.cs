using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Conquest;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class ConquestBeastStatScalerTests
{
    [Fact]
    public void Scale_Level1_MatchesCustomerAnchors()
    {
        var scaling = new ConquestBeastParticipationScalingDef
        {
            CapLevel = 361,
            HpAtLevel1 = 1000,
            HpAtCap = 500000,
            AttackAtLevel1 = 500,
            AttackAtCap = 200000,
            DefenseAtLevel1 = 300,
            DefenseAtCap = 80000
        };
        var (hp, atk, def) = ConquestBeastStatScaler.Scale(1, scaling);
        Assert.Equal(1000, hp);
        Assert.Equal(500, atk);
        Assert.Equal(300, def);
    }

    [Fact]
    public void Scale_Level361_CapsAtCustomerAnchors()
    {
        var scaling = new ConquestBeastParticipationScalingDef { CapLevel = 361, HpAtCap = 500000, AttackAtCap = 200000, DefenseAtCap = 80000 };
        var (hp, atk, def) = ConquestBeastStatScaler.Scale(400, scaling);
        Assert.Equal(500000, hp);
        Assert.Equal(200000, atk);
        Assert.Equal(80000, def);
    }
}
