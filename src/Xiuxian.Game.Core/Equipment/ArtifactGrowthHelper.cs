using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.Equipment;

public static class ArtifactGrowthHelper
{
    public static ArtifactGrowthStatDef StatDefForSlot(string slot, GameConfigStore config)
    {
        var rules = config.ArtifactGrowthRules;
        return slot switch
        {
            "weapon" or "bracelet" => rules.WeaponBracelet,
            "clothes" or "shoes" => rules.ClothesShoes,
            _ => rules.HatBelt
        };
    }

    public static (int Atk, int Def, int Hp) GrowthBonuses(EquipEntry e, GameConfigStore config)
    {
        if (e.GrowthLevel <= 0) return (0, 0, 0);
        var g = StatDefForSlot(e.Slot, config);
        return (
            g.Attack * e.GrowthLevel,
            g.Defense * e.GrowthLevel,
            g.Hp * e.GrowthLevel);
    }

    public static int FeedRequiredForNextLevel(int currentLevel, GameConfigStore config)
    {
        if (currentLevel >= config.ArtifactGrowthRules.MaxGrowthLevel) return 0;
        var list = config.ArtifactGrowthRules.FeedCountPerLevel;
        var idx = Math.Clamp(currentLevel, 0, list.Count - 1);
        return list[idx];
    }

    public static string FormatGrowthLine(EquipEntry e, GameConfigStore config)
    {
        var need = FeedRequiredForNextLevel(e.GrowthLevel, config);
        var fed = e.GrowthFedProgress;
        return need > 0
            ? $"🆙成长:{e.GrowthValue}[{fed}/{need}] Lv{e.GrowthLevel}/{config.ArtifactGrowthRules.MaxGrowthLevel}"
            : $"🆙成长:{e.GrowthValue}[满级]";
    }
}
