using System.Text.Json;

namespace Xiuxian.Tools.Doctor;

internal static class ConquestAncestorSetConfigValidation
{
    private static readonly string[] RequiredParts =
        ["武器", "衣服", "帽子", "腰带", "手镯", "鞋子"];

    private static readonly string[] ForbiddenRootFields =
    [
        "setBonus", "setEffects", "artifact", "immortal", "growth", "skillEffects",
        "equipEffects", "suitCombat", "xianqi", "yiling", "qizu"
    ];

    public static void Validate(JsonElement root, string file, DoctorReport report)
    {
        if (!Path.GetFileName(file).Equals("conquest_ancestor_set_rules.json", StringComparison.OrdinalIgnoreCase))
            return;
        if (!string.Equals(root.GetProperty("status").GetString(), "active", StringComparison.OrdinalIgnoreCase))
            return;

        foreach (var prop in root.EnumerateObject())
        {
            if (ForbiddenRootFields.Any(f =>
                    prop.Name.Contains(f, StringComparison.OrdinalIgnoreCase)))
                report.AddError("conquest-ancestor", file, $"forbidden field in 21C active config: {prop.Name}");
        }

        if (root.GetProperty("source").GetString() != "conquest_beast")
            report.AddError("conquest-ancestor", file, "source must be conquest_beast");

        var setKey = root.GetProperty("set").GetProperty("setKey").GetString() ?? "";
        if (string.IsNullOrWhiteSpace(setKey))
            report.AddError("conquest-ancestor", file, "set.setKey required");

        if (!root.TryGetProperty("set", out var set) || !set.TryGetProperty("parts", out var partsEl))
        {
            report.AddError("conquest-ancestor", file, "set.parts required");
            return;
        }

        var parts = partsEl.EnumerateArray().Select(p => p.GetString() ?? "").Where(s => s.Length > 0).ToList();
        foreach (var req in RequiredParts)
        {
            if (!parts.Any(p => p.Equals(req, StringComparison.Ordinal)))
                report.AddError("conquest-ancestor", file, $"set.parts missing: {req}");
        }

        if (!root.TryGetProperty("namePools", out var pools) || pools.ValueKind != JsonValueKind.Object)
        {
            report.AddError("conquest-ancestor", file, "namePools required");
            return;
        }

        var allNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var req in RequiredParts)
        {
            if (!pools.TryGetProperty(req, out var namesEl) || namesEl.GetArrayLength() < 1)
                report.AddError("conquest-ancestor", file, $"namePools.{req} must have at least 1 name");
            else
            {
                foreach (var n in namesEl.EnumerateArray())
                {
                    var name = n.GetString() ?? "";
                    if (string.IsNullOrWhiteSpace(name))
                        report.AddError("conquest-ancestor", file, $"empty name in pool {req}");
                    else if (!allNames.Add(name))
                        report.AddError("conquest-ancestor", file, $"duplicate ancestor set name: {name}");
                }
            }
        }

        if (!root.TryGetProperty("drop", out var drop))
        {
            report.AddError("conquest-ancestor", file, "drop section required");
            return;
        }

        var chance = drop.GetProperty("baseChance").GetDouble();
        if (chance < 0 || chance > 1)
            report.AddError("conquest-ancestor", file, "drop.baseChance must be 0..1");
        if (drop.GetProperty("pityEvery").GetInt32() < 0)
            report.AddError("conquest-ancestor", file, "drop.pityEvery must be >= 0");
    }
}
