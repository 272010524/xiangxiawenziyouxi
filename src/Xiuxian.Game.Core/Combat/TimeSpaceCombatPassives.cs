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
        GameConfigStore config) =>
        TryOnIncomingDamageCore(session, wxId, currentHp, incomingDamage, maxHp, p, config,
            hp => session.PlayerHp = hp,
            mp => session.PlayerMp = mp);

    public static string? TryOnTeamMemberDamage(
        CombatSession session,
        DungeonCombatant me,
        long incomingDamage,
        PlayerEntity p,
        GameConfigStore config) =>
        TryOnIncomingDamageCore(session, me.WxId, me.Hp, incomingDamage, me.MaxHp, p, config,
            hp => me.Hp = hp,
            mp => me.Mp = mp);

    private static string? TryOnIncomingDamageCore(
        CombatSession session,
        string wxId,
        long currentHp,
        long incomingDamage,
        long maxHp,
        PlayerEntity p,
        GameConfigStore config,
        Action<long> setHp,
        Action<long> setMp)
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
            setHp(snap.Hp);
            setMp(snap.Mp);
            if (session.Team.TryGetValue(wxId, out var c))
            {
                c.Hp = snap.Hp;
                c.Mp = snap.Mp;
                c.Soul = snap.Soul;
                c.PetrifyRoundsLeft = snap.PetrifyRoundsLeft;
                c.BlindRoundsLeft = snap.BlindRoundsLeft;
            }
            used.Huisu++;
            session.PassiveUseCount[wxId] = used;
            session.PendingDodgeAttack = false;
            return $"⏳【回溯】触发！回到上回合（{snap.Hp}/{maxHp}）";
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

    public static void SnapshotPlayer(CombatSession session, string wxId, long hp, long mp) =>
        session.LastRoundSnapshot[wxId] = new CombatRoundSnapshot(hp, mp, 0, 0, 0);

    public static void SnapshotCombatant(CombatSession session, DungeonCombatant c) =>
        session.LastRoundSnapshot[c.WxId] = new CombatRoundSnapshot(c.Hp, c.Mp, c.Soul, c.PetrifyRoundsLeft, c.BlindRoundsLeft);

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

internal readonly record struct CombatRoundSnapshot(
    long Hp,
    long Mp,
    long Soul,
    int PetrifyRoundsLeft,
    int BlindRoundsLeft);

internal sealed class CombatPassiveUseCount
{
    public int Huisu { get; set; }
    public int Shenwei { get; set; }
}
