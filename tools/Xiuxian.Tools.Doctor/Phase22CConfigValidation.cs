using System.Text.Json;

namespace Xiuxian.Tools.Doctor;

internal static class Phase22CConfigValidation
{
    public static void Validate(JsonElement root, string file, string repoRoot, DoctorReport report)
    {
        var name = Path.GetFileName(file);
        if (name.Equals("level_growth_rules.json", StringComparison.OrdinalIgnoreCase))
            ValidateLevelGrowth(root, file, report);
    }

    public static void ValidateGmCommandDoc(string repoRoot, DoctorReport report)
    {
        var path = Path.Combine(repoRoot, "docs", "GM指令总表.md");
        if (!File.Exists(path))
            report.AddError("gm-command-doc", path, "docs/GM指令总表.md missing");
    }

    private static void ValidateLevelGrowth(JsonElement root, string file, DoctorReport report)
    {
        if (!string.Equals(root.GetProperty("status").GetString(), "active", StringComparison.OrdinalIgnoreCase))
            return;
        if (!root.TryGetProperty("bands", out var bands) || bands.ValueKind != JsonValueKind.Array)
        {
            report.AddError("level-growth", file, "bands required");
            return;
        }

        var list = bands.EnumerateArray().Select(b => (
            Min: b.GetProperty("minLevel").GetInt32(),
            Max: b.GetProperty("maxLevel").GetInt32(),
            Hp: b.GetProperty("hp").GetInt32())).OrderBy(x => x.Min).ToList();

        if (list.Count == 0)
        {
            report.AddError("level-growth", file, "bands empty");
            return;
        }

        if (list[0].Min != 1)
            report.AddError("level-growth", file, "must start at level 1");
        if (list[^1].Max < 361)
            report.AddError("level-growth", file, "must include 361+ band");

        for (var i = 0; i < list.Count; i++)
        {
            var b = list[i];
            if (b.Min > b.Max)
                report.AddError("level-growth", file, $"band {b.Min}-{b.Max} invalid");
            if (b.Hp < 0)
                report.AddError("level-growth", file, "growth values must be >= 0");
            if (i > 0 && b.Min != list[i - 1].Max + 1)
                report.AddError("level-growth", file, $"gap/overlap at {b.Min}");
        }
    }
}
