using System.Text.Json;

namespace Xiuxian.Tools.Doctor;

internal static class ConquestConfigValidation
{
    public static void Validate(JsonElement root, string file, DoctorReport report, HashSet<string>? knownItemIds)
    {
        var name = Path.GetFileName(file);
        if (name.Equals("conquest_token_rules.json", StringComparison.OrdinalIgnoreCase))
            ValidateTokenRules(root, file, report);
        if (name.Equals("conquest_sweep_rewards.json", StringComparison.OrdinalIgnoreCase))
            ValidateSweepRewards(root, file, report, knownItemIds);
        if (name.Equals("conquest_token_leveling.json", StringComparison.OrdinalIgnoreCase))
            ValidateTokenLeveling(root, file, report);
        ConquestBeastConfigValidation.Validate(root, file, report, knownItemIds);
        ConquestAncestorSetConfigValidation.Validate(root, file, report);
    }

    private static void ValidateTokenRules(JsonElement root, string file, DoctorReport report)
    {
        if (!string.Equals(root.GetProperty("status").GetString(), "active", StringComparison.OrdinalIgnoreCase))
            return;
        if (root.GetProperty("tokenItemKey").GetString() != "zhengfaling")
            report.AddError("conquest-token", file, "tokenItemKey must be zhengfaling");
        if (root.GetProperty("mercenaryItemKey").GetString() != "guyongling")
            report.AddError("conquest-token", file, "mercenaryItemKey must be guyongling");
        if (root.GetProperty("tianjingPrice").GetInt32() != 1200)
            report.AddError("conquest-token", file, "tianjingPrice must be 1200");
        if (root.GetProperty("dailyLimit").GetInt32() != 300)
            report.AddError("conquest-token", file, "dailyLimit must be 300");
        if (root.GetProperty("resetHour").GetInt32() != 0)
            report.AddError("conquest-token", file, "resetHour must be 0");
        if (root.GetProperty("sweepCostToken").GetInt32() != 1)
            report.AddError("conquest-token", file, "sweepCostToken must be 1");
        var maxBatch = root.GetProperty("maxBatchSweep").GetInt32();
        if (maxBatch <= 0 || maxBatch > 100)
            report.AddError("conquest-token", file, "maxBatchSweep must be 1..100");
        var poolKey = root.GetProperty("baseRewardPoolKey").GetString() ?? "";
        if (string.IsNullOrWhiteSpace(poolKey))
            report.AddError("conquest-token", file, "baseRewardPoolKey required");
    }

    private static void ValidateTokenLeveling(JsonElement root, string file, DoctorReport report)
    {
        if (!string.Equals(root.GetProperty("status").GetString(), "active", StringComparison.OrdinalIgnoreCase))
            return;
        if (!root.TryGetProperty("segments", out var segments) || segments.GetArrayLength() == 0)
        {
            report.AddError("conquest-leveling", file, "segments must not be empty when active");
            return;
        }
        var prevMax = 0;
        foreach (var seg in segments.EnumerateArray())
        {
            var min = seg.GetProperty("minPlayerLevel").GetInt32();
            var max = seg.GetProperty("maxPlayerLevel").GetInt32();
            var uses = seg.GetProperty("usesPerLevel").GetInt32();
            if (min < 1 || max < min)
                report.AddError("conquest-leveling", file, $"invalid level range {min}-{max}");
            if (uses < 1)
                report.AddError("conquest-leveling", file, $"usesPerLevel must be >= 1 for {min}-{max}");
            if (prevMax > 0 && min != prevMax + 1)
                report.AddError("conquest-leveling", file, $"gap or overlap after level {prevMax}, next min {min}");
            prevMax = max;
        }
        if (prevMax < 361)
            report.AddError("conquest-leveling", file, "last segment must cover level 361+");
    }

    private static void ValidateSweepRewards(JsonElement root, string file, DoctorReport report, HashSet<string>? knownItemIds)
    {
        if (!string.Equals(root.GetProperty("status").GetString(), "active", StringComparison.OrdinalIgnoreCase))
            return;
        if (!root.TryGetProperty("pools", out var pools) || pools.GetArrayLength() == 0)
        {
            report.AddError("conquest-rewards", file, "pools must not be empty");
            return;
        }
        foreach (var pool in pools.EnumerateArray())
        {
            var poolKey = pool.GetProperty("poolKey").GetString() ?? "";
            if (string.IsNullOrWhiteSpace(poolKey))
                report.AddError("conquest-rewards", file, "poolKey required");
            foreach (var entry in pool.GetProperty("entries").EnumerateArray())
            {
                var key = entry.GetProperty("itemKey").GetString() ?? "";
                if (knownItemIds is not null && !knownItemIds.Contains(key))
                    report.AddError("conquest-rewards", file, $"itemKey not found: {key}");
                if (entry.GetProperty("weight").GetInt32() <= 0)
                    report.AddError("conquest-rewards", file, $"weight must be > 0 for {key}");
                if (entry.GetProperty("minCount").GetInt32() <= 0)
                    report.AddError("conquest-rewards", file, $"minCount must be > 0 for {key}");
                if (entry.GetProperty("maxCount").GetInt32() < entry.GetProperty("minCount").GetInt32())
                    report.AddError("conquest-rewards", file, $"maxCount < minCount for {key}");
            }
        }
    }
}
