using System.Text.Json;

namespace Xiuxian.Tools.Doctor;

internal static class ConquestBeastConfigValidation
{
    private static readonly string[] ForbiddenItemPrefixes =
    [
        "xianqi_", "artifact_", "zusan", "ancestor", "domain_", "shenji", "taozhuang", "qizu_", "hongmeng_xianqi"
    ];

    public static void Validate(JsonElement root, string file, DoctorReport report, HashSet<string>? knownItemIds)
    {
        var name = Path.GetFileName(file);
        if (name.Equals("conquest_beast_pools.json", StringComparison.OrdinalIgnoreCase))
        {
            if (string.Equals(root.GetProperty("status").GetString(), "draft", StringComparison.OrdinalIgnoreCase))
                report.AddWarning("conquest-beast-draft", file, "conquest_beast_pools.json remains draft; runtime uses conquest_beast_rules.json");
            return;
        }

        if (!name.Equals("conquest_beast_rules.json", StringComparison.OrdinalIgnoreCase))
            return;

        if (!string.Equals(root.GetProperty("status").GetString(), "active", StringComparison.OrdinalIgnoreCase))
            return;

        if (!root.TryGetProperty("battle", out var battle))
        {
            report.AddError("conquest-beast", file, "battle section required");
            return;
        }

        if (battle.GetProperty("durationSeconds").GetInt32() <= 0)
            report.AddError("conquest-beast", file, "battle.durationSeconds must be > 0");
        if (battle.GetProperty("maxRounds").GetInt32() <= 0)
            report.AddError("conquest-beast", file, "battle.maxRounds must be > 0");

        if (!root.TryGetProperty("beastScaling", out var scaling))
        {
            report.AddError("conquest-beast", file, "beastScaling section required");
            return;
        }

        if (scaling.GetProperty("tokenLevelMultiplierPerLevel").GetDouble() <= 0)
            report.AddError("conquest-beast", file, "beastScaling.tokenLevelMultiplierPerLevel must be > 0");
        if (scaling.GetProperty("basePowerRatio").GetDouble() <= 0)
            report.AddError("conquest-beast", file, "beastScaling.basePowerRatio must be > 0");

        if (!root.TryGetProperty("rewards", out var rewards))
        {
            report.AddError("conquest-beast", file, "rewards section required");
            return;
        }

        var poolKey = rewards.GetProperty("poolKey").GetString() ?? "";
        if (string.IsNullOrWhiteSpace(poolKey))
            report.AddError("conquest-beast", file, "rewards.poolKey required");

        if (!root.TryGetProperty("pools", out var pools) || pools.GetArrayLength() == 0)
        {
            report.AddError("conquest-beast", file, "pools must not be empty when active");
            return;
        }

        var foundPool = false;
        foreach (var pool in pools.EnumerateArray())
        {
            var pk = pool.GetProperty("poolKey").GetString() ?? "";
            if (pk.Equals(poolKey, StringComparison.OrdinalIgnoreCase))
                foundPool = true;
            foreach (var entry in pool.GetProperty("entries").EnumerateArray())
            {
                var key = entry.GetProperty("itemKey").GetString() ?? "";
                if (knownItemIds is not null && !knownItemIds.Contains(key))
                    report.AddError("conquest-beast", file, $"itemKey not found: {key}");
                if (entry.GetProperty("weight").GetInt32() <= 0)
                    report.AddError("conquest-beast", file, $"weight must be > 0 for {key}");
                if (entry.GetProperty("minCount").GetInt32() <= 0)
                    report.AddError("conquest-beast", file, $"minCount must be > 0 for {key}");
                if (entry.GetProperty("maxCount").GetInt32() < entry.GetProperty("minCount").GetInt32())
                    report.AddError("conquest-beast", file, $"maxCount < minCount for {key}");
                if (IsForbiddenReward(key))
                    report.AddError("conquest-beast", file, $"forbidden reward item for 21B: {key}");
            }
        }

        if (!foundPool)
            report.AddError("conquest-beast", file, $"rewards.poolKey not found in pools: {poolKey}");
    }

    private static bool IsForbiddenReward(string itemKey)
    {
        if (string.IsNullOrWhiteSpace(itemKey)) return false;
        foreach (var prefix in ForbiddenItemPrefixes)
        {
            if (itemKey.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return itemKey.Contains("祖神", StringComparison.Ordinal)
               || itemKey.Contains("套装", StringComparison.Ordinal);
    }
}
