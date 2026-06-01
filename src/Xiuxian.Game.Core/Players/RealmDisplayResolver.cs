using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.Players;

public static class RealmDisplayResolver
{
    private static readonly string[] ChineseDigits = ["", "一", "二", "三", "四", "五", "六", "七", "八", "九", "十"];

    public static string Resolve(GameConfigStore config, int level, string? ancestorPathKey)
    {
        if (level >= 361 && !string.IsNullOrEmpty(ancestorPathKey))
        {
            var path = config.RealmAscension.AncestorAscension.Paths
                .FirstOrDefault(p => p.Key.Equals(ancestorPathKey, StringComparison.OrdinalIgnoreCase));
            var prefix = path?.DisplayPrefix ?? (ancestorPathKey == RealmItemKeys.AncestorPathCreator ? "创世祖神" : "灭世祖魔");
            var tier = level - 360;
            return $"{prefix}{ToChineseTier(tier)}阶(Lv.{level})";
        }

        foreach (var band in config.RealmLevels.Bands.OrderBy(b => b.MinLevel))
        {
            if (level < band.MinLevel || level > band.MaxLevel)
                continue;

            if (band.UseDetailedAwakening && level <= 30)
                return FormatAwakeningDetailed(level);

            var name = string.IsNullOrWhiteSpace(band.DisplayName) ? band.RealmKey : band.DisplayName;
            if (level <= 30)
                return $"{name}{ToSubPhase(level)}(Lv.{level})";

            return $"{name}(Lv.{level})";
        }

        return config.GetRealmName(level) + $"(Lv.{level})";
    }

    private static string FormatAwakeningDetailed(int level)
    {
        var phase = level switch
        {
            <= 10 => "觉醒前期",
            <= 20 => "觉醒中期",
            _ => "觉醒后期"
        };
        var index = level switch
        {
            <= 10 => level,
            <= 20 => level - 10,
            _ => level - 20
        };
        return $"{phase}{ToChineseTier(index)}阶(Lv.{level})";
    }

    private static string ToSubPhase(int level) => level switch
    {
        <= 10 => "前期",
        <= 20 => "中期",
        _ => "后期"
    };

    private static string ToChineseTier(int n)
    {
        if (n <= 0) return "零";
        if (n <= 10) return ChineseDigits[n];
        if (n < 20) return "十" + ChineseDigits[n - 10];
        var tens = n / 10;
        var ones = n % 10;
        return ChineseDigits[tens] + "十" + (ones == 0 ? "" : ChineseDigits[ones]);
    }
}
