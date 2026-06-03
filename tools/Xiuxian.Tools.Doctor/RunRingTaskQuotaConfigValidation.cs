using System.Text.Json;

namespace Xiuxian.Tools.Doctor;

internal static class RunRingTaskQuotaConfigValidation
{
    private static readonly HashSet<string> AllowedMaterialModes = new(StringComparer.OrdinalIgnoreCase)
        { "random", "highRange", "max" };

    private static readonly HashSet<string> ImplementedCategories = new(StringComparer.OrdinalIgnoreCase)
    {
        "speed_token", "disturb_player", "explore_once", "refine_stone", "dungeon_token",
        "xinfa_canjuan", "unidentified_treasure", "spirit_stones_submit", "lingcao_xuantie",
        "herb_mining_zone_material", "flowers", "bound_tianjing", "pills_or_equipment",
        "alchemy_once", "forge_once", "life_skill_books", "map_taofa", "submit_equipment_by_realm",
        "random_dungeon_ring", "filler"
    };

    public static void Validate(JsonElement root, string file, DoctorReport report, IReadOnlySet<string> knownItemIds)
    {
        if (!Path.GetFileName(file).Equals("run_ring_task_quotas.json", StringComparison.OrdinalIgnoreCase))
            return;
        if (!string.Equals(root.GetProperty("status").GetString(), "active", StringComparison.OrdinalIgnoreCase))
            return;

        var rings = root.TryGetProperty("ringsPerPlan", out var rp) ? rp.GetInt32() : 0;
        if (rings != 100)
            report.AddError("run-ring-quota", file, "ringsPerPlan must be 100");

        if (root.TryGetProperty("rules", out var rules) &&
            rules.TryGetProperty("ringsPerRun", out var rpr) && rpr.GetInt32() != 100)
            report.AddError("run-ring-quota", file, "rules.ringsPerRun must be 100");

        var sumMin = 0;
        var categories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (root.TryGetProperty("per100RingLimits", out var limits) && limits.ValueKind == JsonValueKind.Object)
        {
            foreach (var prop in limits.EnumerateObject())
            {
                if (!categories.Add(prop.Name))
                    report.AddError("run-ring-quota", file, $"duplicate category in per100RingLimits: {prop.Name}");
                if (!ImplementedCategories.Contains(prop.Name))
                    report.AddError("run-ring-quota", file, $"unknown category: {prop.Name}");
                var min = prop.Value.GetProperty("min").GetInt32();
                var max = prop.Value.GetProperty("max").GetInt32();
                if (min > max)
                    report.AddError("run-ring-quota", file, $"{prop.Name}: min > max");
                sumMin += min;
            }
        }

        if (sumMin > 100)
            report.AddError("run-ring-quota", file, $"mandatory min sum {sumMin} exceeds 100 rings");

        if (root.TryGetProperty("requiredCategoriesPer100Rings", out var reqArr) &&
            reqArr.ValueKind == JsonValueKind.Array)
        {
            var seenReq = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var el in reqArr.EnumerateArray())
            {
                var cat = el.GetString() ?? "";
                if (string.IsNullOrWhiteSpace(cat)) continue;
                if (!seenReq.Add(cat))
                    report.AddError("run-ring-quota", file, $"duplicate required category: {cat}");
                if (!ImplementedCategories.Contains(cat))
                    report.AddError("run-ring-quota", file, $"unknown required category: {cat}");
            }
        }

        if (root.TryGetProperty("equipmentTaskRules", out var equip))
        {
            if (equip.TryGetProperty("maxPer100Rings", out var m) && m.GetInt32() > 5)
                report.AddError("run-ring-quota", file, "equipmentTaskRules.maxPer100Rings must be <= 5");
        }

        if (root.TryGetProperty("interfereTask", out var interfere) &&
            interfere.TryGetProperty("cooldownMinutes", out var cd) && cd.GetInt32() != 5)
            report.AddError("run-ring-quota", file, "interfereTask.cooldownMinutes must be 5");

        if (root.TryGetProperty("roundDifficulty", out var rounds) && rounds.ValueKind == JsonValueKind.Array)
        {
            var seen = new HashSet<int>();
            foreach (var r in rounds.EnumerateArray())
            {
                var idx = r.GetProperty("runIndex").GetInt32();
                if (!seen.Add(idx))
                    report.AddError("run-ring-quota", file, $"duplicate roundDifficulty runIndex {idx}");
                var mode = r.GetProperty("materialMode").GetString() ?? "";
                if (!AllowedMaterialModes.Contains(mode))
                    report.AddError("run-ring-quota", file, $"invalid materialMode: {mode}");
            }
            foreach (var required in new[] { 1, 2, 3 })
            {
                if (!seen.Contains(required))
                    report.AddError("run-ring-quota", file, $"roundDifficulty missing runIndex {required}");
            }
        }

        if (root.TryGetProperty("flowersAndBoundTianjingByPlayerLevel", out var tiers))
        {
            var ranges = new List<(int Min, int Max)>();
            foreach (var t in tiers.EnumerateArray())
            {
                ranges.Add((t.GetProperty("minLevel").GetInt32(), t.GetProperty("maxLevel").GetInt32()));
            }
            ranges.Sort((a, b) => a.Min.CompareTo(b.Min));
            for (var i = 1; i < ranges.Count; i++)
            {
                if (ranges[i].Min <= ranges[i - 1].Max)
                    report.AddError("run-ring-quota", file, "flowersAndBoundTianjingByPlayerLevel tiers overlap");
            }
        }

        ValidateTaskItemKeys(root, file, report, knownItemIds);
    }

    private static void ValidateTaskItemKeys(JsonElement root, string file, DoctorReport report, IReadOnlySet<string> knownItemIds)
    {
        _ = root;
        _ = file;
        _ = report;
        _ = knownItemIds;
        // Item keys for run-ring tasks validated via run_ring.json + items.json in RunRingConfigValidation extension.
    }
}
