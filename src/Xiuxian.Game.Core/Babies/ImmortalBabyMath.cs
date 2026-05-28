using Xiuxian.Game.Core.Equipment;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Babies;

public static class ImmortalBabyMath
{
    public const int MaxLevel = 520;
    public const int PartyPowerRequired = 100_000;

    public static int Need(int level) => level >= MaxLevel ? int.MaxValue : level * 50;

    public static int FamilyNeed(int level) => level >= MaxLevel ? int.MaxValue : level * 50;

    public static (long Hp, long Atk, long Def) ParentBonus(ImmortalBabyState? baby)
    {
        if (baby is null || !baby.Active) return (0, 0, 0);
        var lv = Math.Max(1, baby.Level);
        if (lv <= 1) return (0, 0, 0);
        return (lv * lv / 2L + lv * 4L, lv * lv / 4L + lv * 2L, lv * lv / 5L + lv * 2L);
    }

    public static (long Hit, long Dodge, long Crit, long Res, long Spirit, long Soul) FamilyBonus(ImmortalBabyState? baby)
    {
        if (baby is null || !baby.Active) return (0, 0, 0, 0, 0, 0);
        var lv = Math.Max(1, baby.FamilyLevel);
        if (lv <= 1) return (0, 0, 0, 0, 0, 0);
        var baseValue = lv <= 20 ? lv - 1 : 19 + (long)Math.Pow(lv - 20, 1.18);
        baseValue = Math.Max(0, baseValue / 2);
        return (baseValue, baseValue, baseValue, baseValue, baseValue, baseValue);
    }

    public static BabyStats Stats(ImmortalBabyState baby, PlayerEntity? owner = null)
    {
        var lv = Math.Max(1, baby.Level);
        var c = baby.PotConstitution;
        var s = baby.PotStrength;
        var e = baby.PotEndurance;
        var a = baby.PotAgility;
        long hp = lv * 56L + c * 8L + s * 2L + e * 2L + a * 4L;
        long atk = lv * 7L + s * 3L + a;
        long def = lv * 7L + e * 3L + a;
        long hit = lv * 10L + s + a + c;
        long dodge = lv * 10L + a + e;
        long crit = lv * 10L + s + c;
        long res = lv * 10L + c + e;
        long spirit = lv * 18L + c + a * 2L;
        long soul = lv * 16L + s + e * 2L;

        if (owner is not null)
        {
            var data = EquipmentStateHelper.Load(owner);
            foreach (var eqRef in baby.Equipment.Values.Where(x => x.OwnerWxId == owner.WxId))
            {
                var eq = data.Bag.FirstOrDefault(x => x.Id == eqRef.EquipmentId);
                if (eq is null) continue;
                hp += eq.Hp;
                atk += eq.Attack;
                def += eq.Defense;
                hit += eq.WashCount * 5L;
                dodge += eq.WashCount * 5L;
                crit += eq.AffixTier * 20L;
                res += eq.AffixTier * 20L;
            }
        }

        if (lv >= 200)
        {
            hp += 5_000;
            atk += 600;
            def += 600;
        }

        if (lv >= 300)
        {
            hp += 8_000;
            atk += 900;
            def += 900;
            hit += 1_000;
            dodge += 1_000;
            spirit += 1_000;
            soul += 1_000;
        }

        var power = (long)((hp / 2.0 + atk + def + (hit + dodge + crit + res) * 2.0 + spirit + soul) * 1.956);
        return new BabyStats(hp, atk, def, hit, dodge, crit, res, spirit, soul, power);
    }

    public static bool IsEquipmentUsedByBaby(PlayerEntity owner, int equipmentId)
    {
        var baby = PlayerFlagsHelper.Load(owner).ImmortalBaby;
        return baby?.Active == true &&
               baby.Equipment.Values.Any(x => x.OwnerWxId == owner.WxId && x.EquipmentId == equipmentId);
    }
}

public readonly record struct BabyStats(
    long Hp,
    long Atk,
    long Def,
    long Hit,
    long Dodge,
    long Crit,
    long Res,
    long Spirit,
    long Soul,
    long Power);
