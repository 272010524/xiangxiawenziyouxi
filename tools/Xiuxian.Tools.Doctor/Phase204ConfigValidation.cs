using System.Text.Json;

namespace Xiuxian.Tools.Doctor;

internal static class Phase204ConfigValidation
{
    public static void Validate(JsonElement root, string file, string gameRoot, DoctorReport report, HashSet<string> itemIds)
    {
        var name = Path.GetFileName(file);
        if (name.Equals("tianji_shop.json", StringComparison.OrdinalIgnoreCase))
            ValidateTianjiShop(root, file, report, itemIds);
        if (name.StartsWith("equipment_", StringComparison.OrdinalIgnoreCase)
            && root.TryGetProperty("status", out var st)
            && string.Equals(st.GetString(), "active", StringComparison.OrdinalIgnoreCase))
        {
            if (name.Equals("equipment_grade_rates.json", StringComparison.OrdinalIgnoreCase))
                ValidateGradeRates(root, file, report);
            if (name.Equals("equipment_forge_rules.json", StringComparison.OrdinalIgnoreCase))
                ValidateForgeRules(root, file, report, itemIds);
        }
    }

    private static void ValidateTianjiShop(JsonElement root, string file, DoctorReport report, HashSet<string> itemIds)
    {
        if (!string.Equals(root.GetProperty("status").GetString(), "active", StringComparison.OrdinalIgnoreCase))
            return;
        if (!root.TryGetProperty("entries", out var entries) || entries.ValueKind != JsonValueKind.Array)
        {
            report.AddError("tianji-shop", file, "entries array required");
            return;
        }

        var ids = new HashSet<int>();
        foreach (var e in entries.EnumerateArray())
        {
            var id = e.GetProperty("id").GetInt32();
            if (!ids.Add(id))
                report.AddError("tianji-duplicate-id", file, $"duplicate id {id}");
            var price = e.GetProperty("price").GetInt32();
            if (price <= 0) report.AddError("tianji-price", file, $"id {id} price must be > 0");
            var kind = e.GetProperty("kind").GetString() ?? "";
            if (kind == "item")
            {
                var key = e.GetProperty("itemKey").GetString() ?? "";
                if (!itemIds.Contains(key))
                    report.AddError("tianji-item", file, $"id {id} unknown itemKey {key}");
            }
            else if (kind == "times")
            {
                var t = e.GetProperty("timesType").GetString() ?? "";
                if (t is not ("normal_dungeon" or "hard_dungeon" or "battlefield" or "expedition_dungeon"))
                    report.AddError("tianji-times", file, $"id {id} invalid timesType {t}");
            }
            if (e.TryGetProperty("limitPeriod", out var lp) && lp.ValueKind == JsonValueKind.String)
            {
                var period = lp.GetString();
                if (period is not ("daily" or "weekly"))
                    report.AddError("tianji-limit", file, $"id {id} invalid limitPeriod");
            }
        }
    }

    private static void ValidateGradeRates(JsonElement root, string file, DoctorReport report)
    {
        if (!root.TryGetProperty("defaultRates", out var rates)) return;
        var total = rates.EnumerateArray().Sum(x => x.GetProperty("weight").GetDouble());
        if (Math.Abs(total - 100) > 0.01 && Math.Abs(total - 1) > 0.01)
            report.AddError("equipment-grade-sum", file, $"grade weights sum {total}, expected ~100");
        foreach (var g in rates.EnumerateArray())
        {
            var grade = g.GetProperty("grade").GetString() ?? "";
            if (grade.Equals("EX", StringComparison.OrdinalIgnoreCase))
                report.AddError("equipment-ex", file, "EX must not be in normal equipment rates");
        }
    }

    private static void ValidateForgeRules(JsonElement root, string file, DoctorReport report, HashSet<string> itemIds)
    {
        if (!root.TryGetProperty("forgeRules", out var rules)) return;
        foreach (var r in rules.EnumerateArray())
        {
            if (r.TryGetProperty("costItems", out var costs))
            {
                foreach (var c in costs.EnumerateObject())
                {
                    if (!itemIds.Contains(c.Name))
                        report.AddError("forge-cost", file, $"unknown cost item {c.Name}");
                }
            }
        }
    }
}
