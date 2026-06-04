using System.Text.Json;
using Xiuxian.Game.Abstractions.Players;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Domain;
using Xiuxian.Game.Core.Equipment;
using Xiuxian.Game.Core.Babies;
using Xiuxian.Game.Core.HeartMethods;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Specialization;
using Xiuxian.Game.Core.SpiritRoot;
using Xiuxian.Game.Core.Pets;
using Xiuxian.Game.Core.Treasures;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Combat;

public static class AttributeCalculator
{
    public static PlayerSnapshot ToSnapshot(PlayerEntity p, long expToNext, GameConfigStore? config = null)
    {
        var (hp, atk, def, hit, dodge, crit, res) = CalcCombatStats(p, config);
        var setCp = config is not null ? ArtifactSetBonusCalculator.Resolve(p, config)?.CombatPowerFlat ?? 0 : 0;
        var power = CalcCombatPower(hp, atk, def, hit, dodge, crit, res) + GetGmCombatPowerBonus(p) + setCp;

        return new PlayerSnapshot
        {
            Id = p.Id,
            WxId = p.WxId,
            NickName = p.NickName,
            Level = p.Level,
            RealmName = p.RealmName,
            Cultivation = p.Cultivation,
            ExpToNext = expToNext,
            SpiritStones = p.SpiritStones,
            SpiritCrystals = p.SpiritCrystals,
            BoundTianJing = p.BoundTianJing,
            TianJing = p.TianJing,
            PotConstitution = p.PotConstitution,
            PotStrength = p.PotStrength,
            PotEndurance = p.PotEndurance,
            PotAgility = p.PotAgility,
            UnallocatedPotential = p.UnallocatedPotential,
            AfkType = p.AfkType,
            AfkMapId = p.AfkMapId,
            AfkStartedAt = p.AfkStartedAt,
            CurrentMapId = p.CurrentMapId,
            CaveLevel = p.CaveLevel,
            SpiritArrayLevel = p.SpiritArrayLevel,
            CombatPower = power,
            MaxHp = hp,
            Attack = atk,
            Defense = def,
            Hit = hit,
            Dodge = dodge,
            Crit = crit,
            Resilience = res
        };
    }

    public static (long Hp, long Atk, long Def, long Hit, long Dodge, long Crit, long Res) CalcCombatStats(
        PlayerEntity p, GameConfigStore? config = null)
    {
        var c = p.PotConstitution;
        var s = p.PotStrength;
        var e = p.PotEndurance;
        var a = p.PotAgility;

        var hp = c * 8L + s * 2 + e * 2 + a * 4;
        var atk = s * 3L + a;
        var def = e * 3L + a;
        long hit = s + a + c;
        long dodge = a + e;
        long crit = s + c;
        long res = c + e;

        if (config is not null)
        {
            // 统一走 EquipmentJson 已穿戴条目；Load 会在无 JSON 时从 legacy 列迁移，避免与 ParseEquipment 双计。
            var (zHp, zAtk, zDef, _) = EquipmentCombatBonus.Sum(p, config);
            hp += zHp;
            atk += zAtk;
            def += zDef;
            var flags = PlayerFlagsHelper.Load(p);
            var lg = flags.LevelGrowthBonuses;
            if (lg is not null)
            {
                hp += lg.Hp;
                atk += lg.Attack;
                def += lg.Defense;
                hit += lg.Hit;
                dodge += lg.Dodge;
                crit += lg.Crit;
                res += lg.Resilience;
            }
            foreach (var key in flags.ZodiacOwned)
            {
                var sign = config.Zodiac.Signs.FirstOrDefault(s => s.Key == key);
                if (sign is null) continue;
                var pct = sign.GuardBonusPct / 100.0;
                hp += (long)(hp * pct * 0.01);
                atk += (long)(atk * pct * 0.01);
                def += (long)(def * pct * 0.01);
            }
            if (flags.DivineWeaponKey is not null)
            {
                var dw = config.DivineWeapons.TianShenBing.Concat(config.DivineWeapons.MoShenBing)
                    .FirstOrDefault(w => w.Key == flags.DivineWeaponKey);
                if (dw is not null)
                {
                    hp += dw.Hp;
                    atk += dw.Attack;
                    def += dw.Defense;
                    crit += dw.CritRate;
                }
            }

            var realmPct = RealmBonusCalculator.GetTotalBonusPercent(config, p.Level);
            if (realmPct > 0)
            {
                var mul = 1.0 + realmPct / 100.0;
                hp = (long)(hp * mul);
                atk = (long)(atk * mul);
                def = (long)(def * mul);
                hit = (long)(hit * mul);
                dodge = (long)(dodge * mul);
                crit = (long)(crit * mul);
                res = (long)(res * mul);
            }

            var ancestorLevels = RealmAscensionHelper.GetAncestorLevelUps(p);
            if (ancestorLevels > 0 && config.IsRealmAscensionActive)
            {
                var g = config.RealmAscension.AncestorGrowth;
                hp += ancestorLevels * g.HpPerLevel;
                atk += ancestorLevels * g.AttackPerLevel;
                def += ancestorLevels * g.DefensePerLevel;
                hit += ancestorLevels * g.SecondaryPerLevel;
                dodge += ancestorLevels * g.SecondaryPerLevel;
                crit += ancestorLevels * g.SecondaryPerLevel;
                res += ancestorLevels * g.SecondaryPerLevel;
            }
        }

        if (config is not null && !string.IsNullOrEmpty(p.TreasuresJson))
        {
            var (tHp, tAtk, tDef) = TreasureStateHelper.SumEquipped(p, config);
            hp += tHp;
            atk += tAtk;
            def += tDef;
        }

        if (!string.IsNullOrEmpty(p.PartnerWxId))
        {
            var (bHp, bAtk, bDef) = CalcPartnerBondBonus(Math.Max(1, p.PartnerBondLevel));
            hp += bHp;
            atk += bAtk;
            def += bDef;
        }

        var baby = PlayerFlagsHelper.Load(p).ImmortalBaby;
        if (baby?.Active == true)
        {
            var (babyHp, babyAtk, babyDef) = ImmortalBabyMath.ParentBonus(baby);
            hp += babyHp;
            atk += babyAtk;
            def += babyDef;
            var family = ImmortalBabyMath.FamilyBonus(baby);
            hit += family.Hit;
            dodge += family.Dodge;
            crit += family.Crit;
            res += family.Res;
        }

        if (!string.IsNullOrEmpty(p.PetsJson))
        {
            var petState = PetStateHelper.Load(p);
            if (petState.MainIndex >= 0 && petState.MainIndex < petState.Pets.Count)
            {
                var pet = petState.Pets[petState.MainIndex];
                var lv = 1.0 + (pet.Level - 1) * 0.08;
                hp += (long)(pet.Hp * lv);
                atk += (long)(pet.Atk * lv);
                def += (long)(pet.Def * lv);
            }
        }

        if (config is not null)
        {
            var (hmHp, hmAtk, hmDef, _) = HeartMethodStateHelper.SumBonuses(p, config);
            hp += hmHp;
            atk += hmAtk;
            def += hmDef;
            var (skHp, skAtk, skDef, skHit, skDodge, skCrit, skRes) = SkillStateHelper.SumBonuses(p, config);
            hp += skHp;
            atk += skAtk;
            def += skDef;
            hit += skHit;
            dodge += skDodge;
            crit += skCrit;
            res += skRes;
            var (srHp, srAtk, srDef, srHit) = SpiritRootStateHelper.SumBonuses(p, config);
            hp += srHp;
            atk += srAtk;
            def += srDef;
            hit += srHit;
        }
        else
        {
            var (eqAtk, eqDef) = ParseEquipment(p);
            atk += eqAtk;
            def += eqDef;
        }

        if (config is not null)
        {
            var preSet = (hp, atk, def, hit, dodge, crit, res);
            var equipped = new List<EquipEntry>();
            var eqData = EquipmentStateHelper.Load(p);
            foreach (var slot in EquipmentStateHelper.SlotEmoji.Keys)
            {
                var worn = EquipmentStateHelper.GetEquipped(eqData, slot);
                if (worn is not null) equipped.Add(worn);
            }
            var setBonus = ArtifactSetBonusCalculator.Resolve(p, config);
            ArtifactSetBonusCalculator.ApplyPercentBonuses(
                ref hp, ref atk, ref def, ref hit, ref dodge, ref crit, ref res,
                preSet, setBonus, config, equipped);
            var (dHp, dAtk, dDef, dHpPct, _) = DomainBonusCalculator.SumBonuses(p, config);
            hp += dHp;
            atk += dAtk;
            def += dDef;
            if (dHpPct > 0) hp += (long)(hp * dHpPct / 100.0);
            var (kHp, kAtk, kDef, _, kHpPct) = KunlunHeartMethodService.SumBonuses(p, config);
            hp += kHp;
            atk += kAtk;
            def += kDef;
            if (kHpPct > 0) hp += (long)(hp * kHpPct / 100.0);
        }

        ApplyGmAdjustments(p, ref hp, ref atk, ref def, ref hit, ref dodge, ref crit, ref res);
        hp = Math.Max(0, hp);
        atk = Math.Max(0, atk);
        def = Math.Max(0, def);
        hit = Math.Max(0, hit);
        dodge = Math.Max(0, dodge);
        crit = Math.Max(0, crit);
        res = Math.Max(0, res);
        return (hp, atk, def, hit, dodge, crit, res);
    }

    public static long GetGmCombatPowerBonus(PlayerEntity p) => PlayerFlagsHelper.Load(p).GmCombatPowerBonus;

    private static void ApplyGmAdjustments(
        PlayerEntity p,
        ref long hp, ref long atk, ref long def,
        ref long hit, ref long dodge, ref long crit, ref long res)
    {
        var adj = PlayerFlagsHelper.Load(p).GmAttributeAdjustments;
        if (adj.Count == 0) return;
        hp += adj.GetValueOrDefault("hp");
        atk += adj.GetValueOrDefault("atk");
        def += adj.GetValueOrDefault("def");
        hit += adj.GetValueOrDefault("hit");
        dodge += adj.GetValueOrDefault("dodge");
        crit += adj.GetValueOrDefault("crit");
        res += adj.GetValueOrDefault("res");
        var pc = (int)Math.Clamp(adj.GetValueOrDefault("pot_constitution"), int.MinValue, int.MaxValue);
        var ps = (int)Math.Clamp(adj.GetValueOrDefault("pot_strength"), int.MinValue, int.MaxValue);
        var pe = (int)Math.Clamp(adj.GetValueOrDefault("pot_endurance"), int.MinValue, int.MaxValue);
        var pa = (int)Math.Clamp(adj.GetValueOrDefault("pot_agility"), int.MinValue, int.MaxValue);
        if (pc != 0 || ps != 0 || pe != 0 || pa != 0)
        {
            hp += pc * 8L + ps * 2 + pe * 2 + pa * 4;
            atk += ps * 3L + pa;
            def += pe * 3L + pa;
            hit += ps + pa + pc;
            dodge += pa + pe;
            crit += ps + pc;
            res += pc + pe;
        }
    }

    /// <summary>仅潜能+等级加成（不含装备/心法/灵根等）。</summary>
    public static (long Hp, long Atk, long Def, long Hit, long Dodge, long Crit, long Res) CalcPotentialOnlyStats(
        PlayerEntity p)
    {
        var c = p.PotConstitution;
        var s = p.PotStrength;
        var e = p.PotEndurance;
        var a = p.PotAgility;
        var hp = c * 8L + s * 2 + e * 2 + a * 4;
        var atk = s * 3L + a;
        var def = e * 3L + a;
        long hit = s + a + c;
        long dodge = a + e;
        long crit = s + c;
        long res = c + e;
        var levelBonus = p.Level * 10L;
        hp += p.Level * 40L;
        atk += levelBonus / 2;
        def += levelBonus / 2;
        return (hp, atk, def, hit, dodge, crit, res);
    }

    private static (long Atk, long Def) ParseEquipment(PlayerEntity p)
    {
        long atk = 0, def = 0;
        try
        {
            if (!string.IsNullOrEmpty(p.EquippedWeaponJson))
            {
                var w = JsonSerializer.Deserialize<EquipDto>(p.EquippedWeaponJson);
                if (w is not null) atk += w.Attack;
            }
            if (!string.IsNullOrEmpty(p.EquippedArmorJson))
            {
                var a = JsonSerializer.Deserialize<EquipDto>(p.EquippedArmorJson);
                if (a is not null) def += a.Defense;
            }
        }
        catch { /* ignore */ }
        return (atk, def);
    }

    private sealed class EquipDto
    {
        public int Attack { get; set; }
        public int Defense { get; set; }
    }

    public static long CalcCombatPower(long hp, long atk, long def, long hit, long dodge, long crit, long res)
    {
        var fromMain = (long)((hp / 2.0 + atk + def) * 1.956);
        var fromSecondary = (long)((hit + dodge + crit + res) * 2.0 * 1.956);
        return fromMain + fromSecondary;
    }

    private static (long Hp, long Atk, long Def) CalcPartnerBondBonus(int level)
    {
        if (level <= 1) return (0, 0, 0);
        if (level == 22) return (154, 60, 60);
        if (level == 44) return (522, 261, 228);
        return (level * level / 4L + level * 2L, level * level / 8L + level, level * level / 9L + level);
    }
}
