using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Combat;

internal static class TimeSpaceCombatPassives
{
    public static string? TryOnIncomingDamage(
        CombatSession session,
        string wxId,
        long currentHp,
        long incomingDamage,
        long maxHp,
        PlayerEntity p,
        GameConfigStore config)
    {
        if (!config.IsTimeSpacePowersActive || maxHp <= 0 || incomingDamage <= 0) return null;
        var hpAfter = currentHp - incomingDamage;
        if (hpAfter * 100.0 / maxHp >= 50) return null;
        var flags = PlayerFlagsHelper.Load(p);
        flags.TimeSpace ??= new TimeSpacePlayerState();
        if (!flags.TimeSpace.HasHuisu && !flags.TimeSpace.HasShenwei) return null;

        session.PassiveUseCount.TryGetValue(wxId, out var used);
        var huisu = config.TimeSpacePowers.Passives.FirstOrDefault(x => x.Key == "huisu");
        var shenwei = config.TimeSpacePowers.Passives.FirstOrDefault(x => x.Key == "shenwei");

        if (flags.TimeSpace.HasHuisu && huisu is not null && used.Huisu < huisu.MaxPerDuel
            && session.LastRoundSnapshot.TryGetValue(wxId, out var snap))
        {
            session.PlayerHp = snap.Hp;
            session.PlayerMp = snap.Mp;
            used.Huisu++;
            session.PassiveUseCount[wxId] = used;
            session.PendingDodgeAttack = false;
            return $"⏳【回溯】触发！回到上回合状态（{snap.Hp}/{maxHp}）";
        }

        if (flags.TimeSpace.HasShenwei && shenwei is not null && used.Shenwei < shenwei.MaxPerDuel)
        {
            used.Shenwei++;
            session.PassiveUseCount[wxId] = used;
            session.PendingDodgeAttack = true;
            return "✨【神威】已就绪，本次攻击100%闪避";
        }

        return null;
    }

    public static bool ConsumePendingDodge(CombatSession session)
    {
        if (!session.PendingDodgeAttack) return false;
        session.PendingDodgeAttack = false;
        return true;
    }

    public static void SnapshotEndOfRound(CombatSession session, string wxId, long hp, long mp)
    {
        session.LastRoundSnapshot[wxId] = new CombatRoundSnapshot(hp, mp);
    }

    public static void AccumulateFruit(PlayerFlagsState flags, string itemKey, int count, GameConfigStore config)
    {
        if (!config.IsTimeSpacePowersActive) return;
        flags.TimeSpace ??= new TimeSpacePlayerState();
        if (string.Equals(itemKey, "time_fruit", StringComparison.OrdinalIgnoreCase))
        {
            flags.TimeSpace.TimeFruitCount += count;
            if (flags.TimeSpace.TimeFruitCount >= config.TimeSpacePowers.Fruits.TimeFruit.ConsumeCountForPower)
            {
                flags.TimeSpace.TimeFruitCount -= config.TimeSpacePowers.Fruits.TimeFruit.ConsumeCountForPower;
                flags.TimeSpace.HasHuisu = true;
            }
        }
        else if (string.Equals(itemKey, "space_fruit", StringComparison.OrdinalIgnoreCase))
        {
            flags.TimeSpace.SpaceFruitCount += count;
            if (flags.TimeSpace.SpaceFruitCount >= config.TimeSpacePowers.Fruits.SpaceFruit.ConsumeCountForPower)
            {
                flags.TimeSpace.SpaceFruitCount -= config.TimeSpacePowers.Fruits.SpaceFruit.ConsumeCountForPower;
                flags.TimeSpace.HasShenwei = true;
            }
        }
    }
}

internal readonly record struct CombatRoundSnapshot(long Hp, long Mp);

internal sealed class CombatPassiveUseCount
{
    public int Huisu { get; set; }
    public int Shenwei { get; set; }
}
