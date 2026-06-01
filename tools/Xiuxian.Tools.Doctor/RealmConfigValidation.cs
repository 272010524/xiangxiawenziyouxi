using System.Text.Json;

namespace Xiuxian.Tools.Doctor;

internal static class RealmConfigValidation
{
    public static void ValidateActive(JsonElement root, string file, DoctorReport report, HashSet<string> itemKeys)
    {
        if (!file.EndsWith("realm_levels.json", StringComparison.OrdinalIgnoreCase) &&
            !file.EndsWith("realm_exp_curve.json", StringComparison.OrdinalIgnoreCase) &&
            !file.EndsWith("realm_ascension_requirements.json", StringComparison.OrdinalIgnoreCase))
            return;

        if (root.TryGetProperty("status", out var st) &&
            string.Equals(st.GetString(), "draft", StringComparison.OrdinalIgnoreCase))
            return;

        if (file.EndsWith("realm_levels.json", StringComparison.OrdinalIgnoreCase))
            ValidateLevels(root, file, report);
        else if (file.EndsWith("realm_exp_curve.json", StringComparison.OrdinalIgnoreCase))
            ValidateExpCurve(root, file, report);
        else
            ValidateAscension(root, file, report, itemKeys);
    }

    private static void ValidateLevels(JsonElement root, string file, DoctorReport report)
    {
        if (!root.TryGetProperty("bands", out var bands) || bands.ValueKind != JsonValueKind.Array)
        {
            report.AddError("realm-levels", file, "bands array required");
            return;
        }

        var found161 = false;
        foreach (var b in bands.EnumerateArray())
        {
            if (!b.TryGetProperty("minLevel", out var min) || !b.TryGetProperty("maxLevel", out var max))
                continue;
            if (min.GetInt32() == 161 && max.GetInt32() == 170)
            {
                found161 = true;
                var name = b.TryGetProperty("displayName", out var dn) ? dn.GetString() : "";
                if (name != "天仙境")
                    report.AddError("realm-levels", file, "161-170 must be 天仙境");
            }
        }

        if (!found161)
            report.AddError("realm-levels", file, "missing band 161-170");
    }

    private static void ValidateExpCurve(JsonElement root, string file, DoctorReport report)
    {
        if (!root.TryGetProperty("anchors", out var anchors) || anchors.ValueKind != JsonValueKind.Array)
            return;

        var list = anchors.EnumerateArray()
            .Where(a => a.TryGetProperty("level", out _) && a.TryGetProperty("expToNext", out _))
            .Select(a => (Level: a.GetProperty("level").GetInt32(), Exp: a.GetProperty("expToNext").GetInt64()))
            .OrderBy(x => x.Level)
            .ToList();

        if (list.Count == 0)
            return;

        for (var i = 1; i < list.Count; i++)
        {
            if (list[i].Exp < list[i - 1].Exp)
                report.AddError("realm-exp-curve", file, $"exp not increasing at level {list[i].Level}");
        }

        CheckFixed(list, file, report, 211, 150_000_000);
        CheckFixed(list, file, report, 251, 200_000_000);
        CheckFixed(list, file, report, 281, 250_000_000);
        CheckFixed(list, file, report, 331, 350_000_000);
        CheckFixed(list, file, report, 361, 500_000_000);
    }

    private static void CheckFixed(List<(int Level, long Exp)> list, string file, DoctorReport report, int level, long exp)
    {
        var hit = list.FirstOrDefault(x => x.Level == level);
        if (hit.Level == 0)
            report.AddWarning("realm-exp-curve", file, $"anchor level {level} missing (may be bootstrapped at runtime)");
        else if (hit.Exp != exp)
            report.AddError("realm-exp-curve", file, $"level {level} expToNext must be {exp}");
    }

    private static void ValidateAscension(JsonElement root, string file, DoctorReport report, HashSet<string> itemKeys)
    {
        foreach (var key in new[] { "xianqi", "dao_guo_fragment", "shenge", "chuangshi_benyuan", "mieshi_benyuan" })
        {
            if (!itemKeys.Contains(key))
                report.AddError("realm-ascension", file, $"itemKey {key} not found in items.json");
        }

        if (root.TryGetProperty("ancestorGrowth", out var growth))
        {
            if (growth.TryGetProperty("fixedExpPerLevel", out var fe) && fe.GetInt64() != 500_000_000)
                report.AddError("realm-ascension", file, "ancestorGrowth.fixedExpPerLevel must be 500000000");
            if (growth.TryGetProperty("hpPerLevel", out var hp) && hp.GetInt32() != 200)
                report.AddError("realm-ascension", file, "ancestorGrowth.hpPerLevel must be 200");
        }

        if (!root.TryGetProperty("bonusMilestones", out var ms) || ms.ValueKind != JsonValueKind.Array)
            return;

        var m330 = ms.EnumerateArray().FirstOrDefault(x =>
            x.TryGetProperty("level", out var l) && l.GetInt32() == 330);
        if (m330.ValueKind == JsonValueKind.Undefined)
            report.AddError("realm-ascension", file, "missing bonus milestone level 330");
        else if (m330.TryGetProperty("totalBonusPercent", out var p) && Math.Abs(p.GetDouble() - 15.0) > 0.01)
            report.AddError("realm-ascension", file, "level 330 totalBonusPercent must be 15");

        if (root.TryGetProperty("materialTiers", out var tiers))
        {
            ValidateTierCost(tiers, file, report, 281, "xianqi", 1);
            ValidateTierCost(tiers, file, report, 291, "xianqi", 2);
            ValidateTierCost(tiers, file, report, 331, "xianqi", 6);
            ValidateTierCost(tiers, file, report, 331, "dao_guo_fragment", 6);
            ValidateTierCost(tiers, file, report, 331, "shenge", 2);
            ValidateTierCost(tiers, file, report, 351, "xianqi", 10);
        }

        if (root.TryGetProperty("ancestorAscension", out var anc) && anc.TryGetProperty("costs", out var costs))
        {
            RequireCost(costs, file, report, "xianqi", 10);
            RequireCost(costs, file, report, "dao_guo_fragment", 10);
            RequireCost(costs, file, report, "shenge", 6);
        }
    }

    private static void ValidateTierCost(JsonElement tiers, string file, DoctorReport report, int level, string itemKey, int count)
    {
        foreach (var t in tiers.EnumerateArray())
        {
            if (!t.TryGetProperty("minLevel", out var min) || min.GetInt32() != level)
                continue;
            if (!t.TryGetProperty("costsPerLevel", out var costs))
                continue;
            RequireCost(costs, file, report, itemKey, count);
            return;
        }

        report.AddError("realm-ascension", file, $"missing material tier starting at {level}");
    }

    private static void RequireCost(JsonElement costs, string file, DoctorReport report, string itemKey, int count)
    {
        foreach (var c in costs.EnumerateArray())
        {
            if (c.TryGetProperty("itemKey", out var k) && k.GetString() == itemKey &&
                c.TryGetProperty("count", out var n) && n.GetInt32() == count)
                return;
        }

        report.AddError("realm-ascension", file, $"expected cost {itemKey}×{count}");
    }
}
