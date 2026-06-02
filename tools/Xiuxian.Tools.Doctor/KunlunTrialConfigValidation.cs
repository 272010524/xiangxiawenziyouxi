using System.Text.Json;

namespace Xiuxian.Tools.Doctor;

internal static class KunlunTrialConfigValidation
{
    public static void Validate(JsonElement root, string file, DoctorReport report)
    {
        var name = Path.GetFileName(file);
        if (name.Equals("kunlun_trial_ranks.json", StringComparison.OrdinalIgnoreCase))
            ValidateRanks(root, file, report);
        if (name.Equals("kunlun_trial_rules.json", StringComparison.OrdinalIgnoreCase))
            ValidateRules(root, file, report);
    }

    private static void ValidateRanks(JsonElement root, string file, DoctorReport report)
    {
        if (!string.Equals(root.GetProperty("status").GetString(), "active", StringComparison.OrdinalIgnoreCase))
            return;
        var daily = root.GetProperty("dailyAttempts").GetInt32();
        if (daily != 3)
            report.AddError("kunlun-trial", file, "dailyAttempts must be 3");
        var merit = root.GetProperty("trialMerit");
        if (!merit.GetProperty("winAdd").GetBoolean())
            report.AddError("kunlun-trial", file, "trialMerit.winAdd must be true");
        if (merit.GetProperty("loseDeduct").GetBoolean())
            report.AddError("kunlun-trial", file, "trialMerit.loseDeduct must be false");
        if (!merit.GetProperty("afkDeductOnly").GetBoolean())
            report.AddError("kunlun-trial", file, "trialMerit.afkDeductOnly must be true");
        var domains = root.GetProperty("domains").EnumerateArray().Select(d => d.GetProperty("id").GetInt32()).ToList();
        if (domains.Count != 13 || domains.Min() != 1 || domains.Max() != 13)
            report.AddError("kunlun-trial", file, "domains must be ids 1-13");
        if (domains.Distinct().Count() != domains.Count)
            report.AddError("kunlun-trial", file, "domain ids must be unique");
        var rankIds = root.GetProperty("ranks").EnumerateArray().Select(r => r.GetProperty("id").GetInt32()).ToList();
        if (rankIds.Distinct().Count() != rankIds.Count)
            report.AddError("kunlun-trial", file, "rank ids must be unique");
    }

    private static void ValidateRules(JsonElement root, string file, DoctorReport report)
    {
        if (!string.Equals(root.GetProperty("status").GetString(), "active", StringComparison.OrdinalIgnoreCase))
            return;
        if (root.GetProperty("dailyLimit").GetInt32() != 3)
            report.AddError("kunlun-trial-rules", file, "dailyLimit must be 3");
        if (root.GetProperty("loseDeduct").GetBoolean())
            report.AddError("kunlun-trial-rules", file, "loseDeduct must be false");
        if (!root.GetProperty("afkDeductOnly").GetBoolean())
            report.AddError("kunlun-trial-rules", file, "afkDeductOnly must be true");
        var fair = root.GetProperty("fairStats");
        foreach (var key in new[] { "hp", "attack", "defense" })
        {
            if (fair.GetProperty(key).GetInt64() < 0)
                report.AddError("kunlun-trial-rules", file, $"fairStats.{key} must be >= 0");
        }
    }
}
