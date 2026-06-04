namespace Xiuxian.Game.Core.Equipment;

/// <summary>装备副属性键（12 条 + 全四维/全潜能特殊条）。</summary>
public static class EquipmentAffixCatalog
{
    public const string Crit = "crit";
    public const string Hit = "hit";
    public const string Dodge = "dodge";
    public const string Tenacity = "tenacity";
    public const string Constitution = "constitution";
    public const string Strength = "strength";
    public const string Agility = "agility";
    public const string Endurance = "endurance";
    public const string AllFourStats = "all_four_stats";
    public const string AllPotential = "all_potential";

    public static readonly string[] FourDimPool = [Crit, Hit, Dodge, Tenacity];
    public static readonly string[] PotentialPool = [Constitution, Strength, Agility, Endurance];

    public static string Display(string key, int value) => key switch
    {
        Crit => $"💢暴击:{value}",
        Hit => $"🎯命中:{value}",
        Dodge => $"💨闪避:{value}",
        Tenacity => $"🪙韧性:{value}",
        Constitution => $"💟体质:{value}",
        Strength => $"💪力量:{value}",
        Agility => $"⚡敏捷:{value}",
        Endurance => $"🔋耐力:{value}",
        AllFourStats => $"⭐全四维:{value}",
        AllPotential => $"⭐全潜能:{value}",
        _ => $"{key}:{value}"
    };

    public static string PrimaryEmoji(string slot) => slot switch
    {
        "weapon" or "bracelet" => "🗡",
        "clothes" or "shoes" => "🛡",
        _ => "🩸"
    };
}
