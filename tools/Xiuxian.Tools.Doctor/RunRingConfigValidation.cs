using System.Text.Json;

namespace Xiuxian.Tools.Doctor;

internal static class RunRingConfigValidation
{
    public static void Validate(JsonElement root, string file, DoctorReport report)
    {
        if (!Path.GetFileName(file).Equals("run_ring.json", StringComparison.OrdinalIgnoreCase))
            return;
        if (root.ValueKind != JsonValueKind.Object)
            return;

        if (!root.TryGetProperty("minPlayerLevel", out var minLv) || minLv.GetInt32() != 91)
            report.AddError("run-ring", file, "minPlayerLevel must be 91");
        if (!root.TryGetProperty("weeklyResetChances", out var resetCh) || resetCh.GetInt32() != 1)
            report.AddError("run-ring", file, "weeklyResetChances must be 1");
        if (!root.TryGetProperty("hundredRingLingshi", out var lingshi))
        {
            report.AddError("run-ring", file, "hundredRingLingshi required");
            return;
        }
        if (lingshi.GetProperty("level91").GetInt64() != 2_000_000)
            report.AddError("run-ring", file, "hundredRingLingshi.level91 must be 2000000");
        if (lingshi.GetProperty("level360").GetInt64() != 20_000_000)
            report.AddError("run-ring", file, "hundredRingLingshi.level360 must be 20000000");
        if (lingshi.GetProperty("level361Plus").GetInt64() != 20_000_000)
            report.AddError("run-ring", file, "hundredRingLingshi.level361Plus must be 20000000");
        if (!root.TryGetProperty("level361PlusCultivationPerHundred", out var cult361) ||
            cult361.GetInt64() != 100_000_000)
            report.AddError("run-ring", file, "level361PlusCultivationPerHundred must be 100000000");

        if (!root.TryGetProperty("hundredRingExpPercentTiers", out var tiers) ||
            tiers.ValueKind != JsonValueKind.Array || tiers.GetArrayLength() == 0)
        {
            report.AddError("run-ring", file, "hundredRingExpPercentTiers must not be empty");
            return;
        }

        var ranges = new List<(int Min, int Max)>();
        foreach (var tier in tiers.EnumerateArray())
        {
            var min = tier.GetProperty("minLevel").GetInt32();
            var max = tier.GetProperty("maxLevel").GetInt32();
            if (min > max)
                report.AddError("run-ring", file, $"tier minLevel {min} > maxLevel {max}");
            if (tier.GetProperty("percentOfLevelExp").GetInt32() <= 0)
                report.AddError("run-ring", file, "percentOfLevelExp must be > 0");
            ranges.Add((min, max));
        }
        ranges.Sort((a, b) => a.Min.CompareTo(b.Min));
        for (var i = 1; i < ranges.Count; i++)
        {
            if (ranges[i].Min <= ranges[i - 1].Max)
                report.AddError("run-ring", file, "hundredRingExpPercentTiers must not overlap");
        }
    }
}
