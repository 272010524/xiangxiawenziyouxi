using Xiuxian.Game.Content;

namespace Xiuxian.Game.Core.Equipment;

public static class EquipmentDisplayFormatter
{
    public static string FormatEntryBlock(EquipEntry e, bool showCaps = false, GameConfigStore? config = null)
    {
        var emoji = EquipmentStateHelper.SlotEmoji.GetValueOrDefault(e.Slot, "📦");
        var setTag = EquipmentStateHelper.FormatSetTag(e);
        var lines = new List<string>
        {
            $"{emoji}{setTag}{e.Name}🔒",
            $"🌟评分:{e.Grade} 💧洗练:{e.WashCount}"
        };
        if (e.IsArtifact && config is not null)
            lines.Add(ArtifactGrowthHelper.FormatGrowthLine(e, config));
        AppendPrimary(lines, e, showCaps);
        foreach (var a in e.Affixes)
            lines.Add(EquipmentAffixCatalog.Display(a.Key, a.Value));
        if (e.Enchant is not null)
        {
            lines.Add($"⭐附灵:{e.Enchant.TierDisplay}{e.Enchant.QualityDisplay}");
            if (e.Enchant.FlatAttack > 0) lines.Add($"🗡+{e.Enchant.FlatAttack}");
            if (e.Enchant.FlatDefense > 0) lines.Add($"🛡+{e.Enchant.FlatDefense}");
            if (e.Enchant.FlatHp > 0) lines.Add($"🩸+{e.Enchant.FlatHp}");
            if (e.Enchant.SpecialDisplay is not null)
                lines.Add($"✨{e.Enchant.SpecialDisplay}");
        }
        return string.Join("\n", lines);
    }

    private static void AppendPrimary(List<string> lines, EquipEntry e, bool showCaps)
    {
        if (e.Attack > 0)
            lines.Add(showCaps && e.CapAttack > 0
                ? $"🗡攻击:{e.Attack}({e.CapAttack})"
                : $"🗡攻击:{e.Attack}");
        if (e.Defense > 0)
            lines.Add(showCaps && e.CapDefense > 0
                ? $"🛡防御:{e.Defense}({e.CapDefense})"
                : $"🛡防御:{e.Defense}");
        if (e.Hp > 0)
            lines.Add(showCaps && e.CapHp > 0
                ? $"🩸生命:{e.Hp}({e.CapHp})"
                : $"🩸生命:{e.Hp}");
    }
}
