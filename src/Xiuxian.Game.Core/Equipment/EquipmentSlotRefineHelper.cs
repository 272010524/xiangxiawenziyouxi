using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.Equipment;

public static class EquipmentSlotRefineHelper
{
    public static SlotRefineProgress GetOrCreate(ZhengfaEquipmentData data, string slot)
    {
        if (!data.SlotRefine.TryGetValue(slot, out var p))
        {
            p = new SlotRefineProgress();
            data.SlotRefine[slot] = p;
        }
        return p;
    }

    public static int ExpToNext(SlotRefineProgress prog, GameConfigStore config)
    {
        var steps = config.EquipmentRefineRules.ExpPerLevel;
        var step = steps.FirstOrDefault(s => s.Level == prog.Level);
        if (step is not null) return step.ExpToNext;
        if (prog.Level >= 99) return 5000;
        return 10 + prog.Level * 50;
    }

    public static int ResolveSmeltExp(EquipEntry entry, GameConfigStore config)
    {
        var tier = EquipmentStatRollEngine.ResolveWashTier(entry);
        return config.EquipmentRefineRules.SmeltYields.FirstOrDefault(y => y.TierKey == tier)?.Exp
               ?? config.EquipmentRefineRules.SmeltYields.FirstOrDefault(y => y.TierKey == "normal")?.Exp
               ?? 2;
    }

    public static (int Atk, int Def, int Hp) SlotBonuses(string slot, int level, GameConfigStore config)
    {
        var rules = config.EquipmentRefineRules;
        var max = rules.RefineLevelRange.MaxLevel;
        if (max <= 0) max = 100;
        var ratio = level / (double)max;
        return slot switch
        {
            "weapon" or "bracelet" => ((int)(rules.MaxLevelBonusAttack * ratio), 0, 0),
            "clothes" or "shoes" => (0, (int)(rules.MaxLevelBonusDefense * ratio), 0),
            _ => (0, 0, (int)(rules.MaxLevelBonusHp * ratio))
        };
    }

    public static void AddExp(ZhengfaEquipmentData data, string slot, int exp, GameConfigStore config)
    {
        var prog = GetOrCreate(data, slot);
        var maxLv = config.EquipmentRefineRules.RefineLevelRange.MaxLevel;
        if (prog.Level >= maxLv) return;
        prog.Exp += exp;
        while (prog.Level < maxLv)
        {
            var need = ExpToNext(prog, config);
            if (prog.Exp < need) break;
            prog.Exp -= need;
            prog.Level++;
        }
        if (prog.Level >= maxLv)
        {
            prog.Level = maxLv;
            prog.Exp = 0;
        }
    }

    public static string FormatRefinePanel(ZhengfaEquipmentData data, GameConfigStore config)
    {
        var lines = new List<string> { "====🧙装备精炼🧙====" };
        foreach (var (slot, emoji) in EquipmentStateHelper.SlotEmoji)
        {
            var prog = GetOrCreate(data, slot);
            var (atk, def, hp) = SlotBonuses(slot, prog.Level, config);
            var need = prog.Level >= config.EquipmentRefineRules.RefineLevelRange.MaxLevel
                ? 0
                : ExpToNext(prog, config);
            var stat = atk > 0 ? $"🗡攻击+{atk}" : def > 0 ? $"🛡防御+{def}" : $"🩸生命+{hp}";
            lines.Add($"""
                {emoji}{EquipmentStateHelper.SlotCn[slot]}    精炼等级：{prog.Level}
                ⏫经验:[{prog.Exp}/{need}]
                {stat}
                --------------------------
                """);
        }
        lines.Add("================");
        lines.Add("【熔炼#编号】熔炼装备获精炼经验");
        lines.Add("【一键熔炼#境界】批量熔炼（保留S+与已附灵）");
        return string.Join("\n", lines);
    }
}
