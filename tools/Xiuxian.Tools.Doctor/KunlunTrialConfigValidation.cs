using System.Text.Json;

namespace Xiuxian.Tools.Doctor;

internal static class KunlunTrialConfigValidation
{
    private static readonly HashSet<string> AllowedModes = new(StringComparer.OrdinalIgnoreCase)
        { "1V1", "2V2", "3V3" };

    public static void Validate(JsonElement root, string file, DoctorReport report, HashSet<string>? knownItemIds = null)
    {
        var name = Path.GetFileName(file);
        if (name.Equals("kunlun_trial_ranks.json", StringComparison.OrdinalIgnoreCase))
            ValidateRanks(root, file, report);
        if (name.Equals("kunlun_trial_rules.json", StringComparison.OrdinalIgnoreCase))
            ValidateRules(root, file, report, knownItemIds);
    }

    private static void ValidateRanks(JsonElement root, string file, DoctorReport report)
    {
        if (!string.Equals(root.GetProperty("status").GetString(), "active", StringComparison.OrdinalIgnoreCase))
            return;
        var daily = root.GetProperty("dailyAttempts").GetInt32();
        if (daily != 3)
            report.AddError("kunlun-trial", file, "dailyAttempts must be 3");
        var rankIds = root.GetProperty("ranks").EnumerateArray().Select(r => r.GetProperty("id").GetInt32()).ToList();
        if (rankIds.Distinct().Count() != rankIds.Count)
            report.AddError("kunlun-trial", file, "rank ids must be unique");
        if (!rankIds.Contains(9))
            report.AddError("kunlun-trial", file, "rank id 9 (真传弟子) must exist");
        foreach (var r in root.GetProperty("ranks").EnumerateArray())
        {
            if (r.GetProperty("starsPerStage").GetInt32() < 1)
                report.AddError("kunlun-trial", file, "starsPerStage must be >= 1");
        }
    }

    private static void ValidateRules(JsonElement root, string file, DoctorReport report, HashSet<string>? knownItemIds)
    {
        if (!string.Equals(root.GetProperty("status").GetString(), "active", StringComparison.OrdinalIgnoreCase))
            return;
        if (root.GetProperty("dailyLimit").GetInt32() != 3)
            report.AddError("kunlun-trial-rules", file, "dailyLimit must be 3");
        if (root.GetProperty("battleDurationSeconds").GetInt32() != 480)
            report.AddError("kunlun-trial-rules", file, "battleDurationSeconds must be 480");
        if (root.GetProperty("killTarget").GetInt32() != 30)
            report.AddError("kunlun-trial-rules", file, "killTarget must be 30");
        if (!root.GetProperty("allowAiFill").GetBoolean())
            report.AddError("kunlun-trial-rules", file, "allowAiFill must be true");

        var modes = root.GetProperty("enabledModes").EnumerateArray()
            .Select(e => e.GetString() ?? "").Where(s => s.Length > 0).ToList();
        if (modes.Count == 0)
            report.AddError("kunlun-trial-rules", file, "enabledModes must not be empty");
        foreach (var m in modes)
        {
            var norm = m.ToUpperInvariant();
            if (!AllowedModes.Contains(norm))
                report.AddError("kunlun-trial-rules", file, $"enabledModes invalid: {m}");
        }
        var defaultMode = (root.TryGetProperty("defaultMode", out var dm) ? dm.GetString() : "1V1")?.ToUpperInvariant() ?? "1V1";
        if (!modes.Any(x => string.Equals(x, defaultMode, StringComparison.OrdinalIgnoreCase)))
            report.AddError("kunlun-trial-rules", file, "defaultMode must be in enabledModes");

        if (root.TryGetProperty("trialMerit", out var merit))
        {
            if (merit.GetProperty("enabled").GetBoolean())
                report.AddError("kunlun-trial-rules", file, "trialMerit.enabled must be false");
        }

        if (root.TryGetProperty("maxRankReward", out var reward))
        {
            if (!reward.GetProperty("oncePerLife").GetBoolean())
                report.AddError("kunlun-trial-rules", file, "maxRankReward.oncePerLife must be true");
            foreach (var item in reward.GetProperty("items").EnumerateArray())
            {
                var key = item.GetProperty("itemKey").GetString() ?? "";
                if (knownItemIds is not null && !knownItemIds.Contains(key))
                    report.AddError("kunlun-trial-rules", file, $"maxRankReward itemKey not found: {key}");
            }
        }

        var fair = root.TryGetProperty("fairTemplate", out var ft) ? ft : root.GetProperty("fairStats");
        foreach (var key in new[] { "hp", "attack", "defense" })
        {
            if (fair.GetProperty(key).GetInt64() < 1)
                report.AddError("kunlun-trial-rules", file, $"fairTemplate.{key} must be >= 1");
        }
    }
}
