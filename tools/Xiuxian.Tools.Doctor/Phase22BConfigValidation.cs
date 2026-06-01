using System.Text.Json;

namespace Xiuxian.Tools.Doctor;

internal static class Phase22BConfigValidation
{
    private static readonly HashSet<string> ValidNamePoolSlots = new(StringComparer.OrdinalIgnoreCase)
    {
        "weapon", "armor", "shoes", "helmet", "bracelet", "belt",
    };

    private static readonly string[] AncestorSetNames =
    [
        "莽荒神雷刀", "无间逍遥扇", "大日涅槃枪", "沧寒鸣玉琴", "天璇元屠剑", "鸿蒙冰皇扇",
        "八卦紫授仙衣", "玉清天元冠", "万法混天绫", "九彩琉璃镯", "夸父追日靴",
    ];

    public static void Validate(JsonElement root, string file, string gameRoot, DoctorReport report)
    {
        var name = Path.GetFileName(file);
        if (name.Equals("equipment_realms.json", StringComparison.OrdinalIgnoreCase))
            ValidateEquipmentRealms(root, file, report);
        if (name.Equals("equipment_name_pools_by_level.json", StringComparison.OrdinalIgnoreCase))
            ValidateNamePoolsByLevel(root, file, report, gameRoot);
        if (name.Equals("conquest_ancestor_set_name_pools.json", StringComparison.OrdinalIgnoreCase))
            ValidateAncestorDraft(root, file, report);
    }

    private static void ValidateEquipmentRealms(JsonElement root, string file, DoctorReport report)
    {
        if (!string.Equals(root.GetProperty("status").GetString(), "active", StringComparison.OrdinalIgnoreCase))
            return;
        if (!root.TryGetProperty("realmBands", out var bands) || bands.ValueKind != JsonValueKind.Array)
        {
            report.AddError("equipment-realms", file, "realmBands required");
            return;
        }

        var list = bands.EnumerateArray().Select(ParseRealmBand).OrderBy(b => b.Min).ToList();
        if (list.Count == 0)
        {
            report.AddError("equipment-realms", file, "realmBands empty");
            return;
        }

        if (list[0].Min != 1)
            report.AddError("equipment-realms", file, $"first band must start at 1, got {list[0].Min}");
        for (var i = 0; i < list.Count; i++)
        {
            var b = list[i];
            if (b.Min > b.Max)
                report.AddError("equipment-realms", file, $"band {b.Key} minLevel > maxLevel");
            if (i > 0 && b.Min != list[i - 1].Max + 1)
                report.AddError("equipment-realms", file, $"gap/overlap between {list[i - 1].Key} and {b.Key}");
        }

        if (list[^1].Max < 360)
            report.AddError("equipment-realms", file, $"must cover through 360, ends at {list[^1].Max}");
        if (list[^1].Max > 360)
            report.AddWarning("equipment-realms", file, $"bands extend beyond 360 to {list[^1].Max}");
    }

    private static void ValidateNamePoolsByLevel(JsonElement root, string file, DoctorReport report, string gameRoot)
    {
        if (!string.Equals(root.GetProperty("status").GetString(), "active", StringComparison.OrdinalIgnoreCase))
            return;
        if (!root.TryGetProperty("bands", out var bands) || bands.ValueKind != JsonValueKind.Array)
        {
            report.AddError("name-pool-by-level", file, "bands required");
            return;
        }

        var covered = new List<(int Min, int Max)>();
        foreach (var band in bands.EnumerateArray())
        {
            var min = band.GetProperty("minLevel").GetInt32();
            var max = band.GetProperty("maxLevel").GetInt32();
            if (min > max)
                report.AddError("name-pool-band", file, $"band {min}-{max} min > max");
            covered.Add((min, max));

            if (!band.TryGetProperty("slots", out var slots) || slots.ValueKind != JsonValueKind.Object)
                continue;

            foreach (var slotProp in slots.EnumerateObject())
            {
                if (!ValidNamePoolSlots.Contains(slotProp.Name))
                    report.AddError("name-pool-slot", file, $"invalid slot {slotProp.Name}");
                if (slotProp.Value.ValueKind != JsonValueKind.Array) continue;

                var names = new HashSet<string>(StringComparer.Ordinal);
                foreach (var entry in slotProp.Value.EnumerateArray())
                {
                    var n = entry.GetProperty("name").GetString() ?? "";
                    if (string.IsNullOrWhiteSpace(n))
                        report.AddError("name-pool-empty", file, $"empty name in {min}-{max}/{slotProp.Name}");
                    if (!names.Add(n))
                        report.AddError("name-pool-dup", file, $"duplicate {n} in {min}-{max}/{slotProp.Name}");
                    if (AncestorSetNames.Contains(n))
                        report.AddError("name-pool-ancestor", file, $"ancestor set name in normal pool: {n}");
                }
            }
        }

        ValidateRealmsHaveNamePools(gameRoot, covered, file, report);
    }

    private static void ValidateRealmsHaveNamePools(
        string gameRoot,
        List<(int Min, int Max)> nameBands,
        string file,
        DoctorReport report)
    {
        var realmsPath = Path.Combine(gameRoot, "equipment_realms.json");
        if (!File.Exists(realmsPath)) return;
        using var doc = DoctorFs.ParseJson(realmsPath);
        if (!doc.RootElement.TryGetProperty("realmBands", out var realms)) return;

        const int forgeCap = 360;
        foreach (var r in realms.EnumerateArray())
        {
            var min = r.GetProperty("minLevel").GetInt32();
            var max = r.GetProperty("maxLevel").GetInt32();
            if (min > forgeCap) continue;
            var checkMax = Math.Min(max, forgeCap);
            var hasPool = nameBands.Any(b => b.Min <= checkMax && b.Max >= min);
            if (!hasPool)
            {
                if (min >= 281)
                    report.AddWarning("name-pool-281", file,
                        $"281-360 无等级段名称池，普通锻造将回退 legacy 池（{min}-{max}）");
                else
                    report.AddError("name-pool-missing", file, $"no name pool for realm band {min}-{max}");
            }
        }
    }

    private static void ValidateAncestorDraft(JsonElement root, string file, DoctorReport report)
    {
        if (!string.Equals(root.GetProperty("status").GetString(), "draft", StringComparison.OrdinalIgnoreCase))
            report.AddWarning("ancestor-pool", file, "expected status=draft");
        report.AddWarning("ancestor-pool-runtime", file, "祖神套装名称池未接入运行时，仅征伐后续阶段使用");
    }

    private static (string Key, int Min, int Max) ParseRealmBand(JsonElement b) =>
        (b.GetProperty("key").GetString() ?? "", b.GetProperty("minLevel").GetInt32(), b.GetProperty("maxLevel").GetInt32());
}
