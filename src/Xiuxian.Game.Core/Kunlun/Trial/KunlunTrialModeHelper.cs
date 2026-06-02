using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.Kunlun.Trial;

internal static class KunlunTrialModeHelper
{
    public static int PlayersPerSide(string mode) =>
        KunlunTrialRulesConfigFile.NormalizeModeKey(mode) switch
        {
            "2V2" => 2,
            "3V3" => 3,
            _ => 1
        };

    public static string ResolveDefaultMode(KunlunTrialRulesConfigFile rules)
    {
        var enabled = rules.ResolveEnabledModes();
        var def = KunlunTrialRulesConfigFile.NormalizeModeKey(rules.DefaultMode);
        if (enabled.Contains(def, StringComparer.OrdinalIgnoreCase)) return def;
        return enabled[0];
    }

    public static bool IsModeEnabled(KunlunTrialRulesConfigFile rules, string mode)
    {
        var key = KunlunTrialRulesConfigFile.NormalizeModeKey(mode);
        return rules.ResolveEnabledModes().Contains(key, StringComparer.OrdinalIgnoreCase);
    }
}
