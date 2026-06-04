using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Equipment;

public static class EquipmentCombatBonus
{
    public static (long Hp, long Atk, long Def, string? SetBonusLine) Sum(
        PlayerEntity p, GameConfigStore config)
    {
        var data = EquipmentStateHelper.Load(p);
        long hp = 0, atk = 0, def = 0;
        var equipped = new List<EquipEntry>();
        foreach (var slot in EquipmentStateHelper.SlotEmoji.Keys)
        {
            var e = EquipmentStateHelper.GetEquipped(data, slot);
            if (e is null) continue;
            var (rAtk, rDef, rHp) = config.IsEquipmentRefineRulesActive
                ? EquipmentSlotRefineHelper.SlotBonuses(slot, EquipmentSlotRefineHelper.GetOrCreate(data, slot).Level, config)
                : (e.RefineBonus, e.RefineBonus / 2, e.RefineBonus * 2);
            hp += e.Hp + rHp;
            atk += e.Attack + rAtk;
            def += e.Defense + rDef;
            if (e.Enchant is not null)
            {
                atk += e.Enchant.FlatAttack;
                def += e.Enchant.FlatDefense;
                hp += e.Enchant.FlatHp;
            }
            if (e.IsArtifact && config.IsArtifactGrowthActive)
            {
                var (gAtk, gDef, gHp) = ArtifactGrowthHelper.GrowthBonuses(e, config);
                atk += gAtk;
                def += gDef;
                hp += gHp;
            }
            equipped.Add(e);
        }

        string? setLine = null;
        foreach (var set in config.EquipmentSets.Sets)
        {
            if (p.Level < set.MinLevel) continue;
            var count = equipped.Count(e =>
                e.Name.Contains(set.Name, StringComparison.Ordinal) ||
                e.Grade.Contains(set.Key, StringComparison.OrdinalIgnoreCase));
            if (count < 2) continue;
            var tier = set.BonusTiers.OrderByDescending(t => t.Pieces).FirstOrDefault(t => count >= t.Pieces);
            if (tier is null) continue;
            var mulAtk = 1 + tier.AtkPct / 100.0;
            var mulDef = 1 + tier.DefPct / 100.0;
            var mulHp = 1 + tier.HpPct / 100.0;
            atk = (long)(atk * mulAtk);
            def = (long)(def * mulDef);
            hp = (long)(hp * mulHp);
            setLine = $"【{set.Name}】{count}件：攻+{tier.AtkPct}% 防+{tier.DefPct}% 血+{tier.HpPct}%";
            break;
        }

        return (hp, atk, def, setLine);
    }
}
