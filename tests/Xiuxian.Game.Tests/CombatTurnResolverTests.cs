using Xunit;
using Xiuxian.Game.Core.Combat;

namespace Xiuxian.Game.Tests;

public sealed class CombatTurnResolverTests
{
    [Fact]
    public void Resolve_BasicAttack_ReturnsPositiveDamage()
    {
        var profile = CombatEngagementProfile.For(CombatMode.Boss);
        var result = CombatTurnResolver.Resolve(10_000, 5_000, null, profile);
        Assert.True(result.DamageDealt > 0);
        Assert.True(result.DamageTaken > 0);
    }

    [Fact]
    public void RunRingTaofaProfile_HasLongerAttackCooldownThanBoss()
    {
        var ring = CombatEngagementProfile.For(CombatMode.RunRingTaofa);
        var boss = CombatEngagementProfile.For(CombatMode.Boss);
        Assert.True(ring.AttackCooldownSeconds > boss.AttackCooldownSeconds);
    }
}
