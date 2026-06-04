using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Equipment;

public static class EquipmentForgeSuccessCalculator
{
    public static double CalcArtifactForgeSuccessPercent(PlayerEntity p, GameConfigStore config)
    {
        var rules = config.ArtifactForgeRules;
        var life = config.LifeSkills;
        var rate = rules.BaseSuccessPercent;
        rate += p.ForgeLevel * rules.ForgeLevelBonusPercent;
        rate += p.ForgeLevel * (rules.ForgeEnhanceBonusPercentPerLevel > 0
            ? rules.ForgeEnhanceBonusPercentPerLevel
            : life.ForgeEnhancePercentPerLevel);
        if (HasTianjieCauldron(p, config))
            rate += rules.TianjieCauldronBonusPercent;
        var flags = PlayerFlagsHelper.Load(p);
        if (flags.DivineForgeBonusPct > 0)
        {
            rate += flags.DivineForgeBonusPct;
            flags.DivineForgeBonusPct = 0;
            PlayerFlagsHelper.Save(p, flags);
        }
        return Math.Min(rules.MaxSuccessPercent, rate);
    }

    public static double CalcNormalForgeSuccessRate(PlayerEntity p, GameConfigStore config, double baseRate)
    {
        var life = config.LifeSkills;
        var pct = baseRate * 100.0;
        pct += p.ForgeLevel * life.ForgeSuccessPercentPerLevel;
        pct += p.ForgeLevel * life.ForgeEnhancePercentPerLevel;
        if (HasTianjieCauldron(p, config))
            pct += config.ArtifactForgeRules.TianjieCauldronBonusPercent;
        return Math.Min(100.0, pct) / 100.0;
    }

    private static bool HasTianjieCauldron(PlayerEntity p, GameConfigStore config)
    {
        var key = config.ArtifactForgeRules.TianjieCauldronItemKey;
        if (string.IsNullOrEmpty(key)) return false;
        return InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), key) > 0;
    }

    public static string FormatBonusLine(PlayerEntity p, GameConfigStore config, bool artifact)
    {
        var life = config.LifeSkills;
        var tian = HasTianjieCauldron(p, config) ? config.ArtifactForgeRules.TianjieCauldronBonusPercent : 0;
        var cap = artifact ? config.ArtifactForgeRules.MaxSuccessPercent : 100;
        return $"成功率加成：锻造Lv{p.ForgeLevel} +强化{p.ForgeLevel * life.ForgeEnhancePercentPerLevel:F1}% +天阶{tian:F0}%（上限{cap:F0}%）";
    }
}
