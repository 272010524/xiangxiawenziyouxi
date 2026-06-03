using System.Text.Json;

namespace Xiuxian.Tools.Doctor;

internal static class RunRingBoxConfigValidation
{
    private static readonly HashSet<string> ForbiddenRewardTypes =
    [
        "domain_skill_book",
        "divine_skill_book",
        "god_skill_book",
        "dao_fruit_skill_book",
        "domain_skill",
        "divine_skill",
    ];
    public static void Validate(JsonElement root, string file, DoctorReport report, HashSet<string>? knownItemIds)
    {
        if (!file.EndsWith("run_ring_boxes.json", StringComparison.OrdinalIgnoreCase))
            return;
        if (!string.Equals(root.GetProperty("status").GetString(), "active", StringComparison.OrdinalIgnoreCase))
            return;

        var known = knownItemIds ?? new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        RequireItem(known, "qiankun_box", file, report);
        RequireItem(known, "hongmeng_box", file, report);
        RequireItem(known, "hongmeng_xianqi", file, report);

        if (!root.TryGetProperty("boxes", out var boxes))
        {
            report.AddError("run-ring-box", file, "boxes required");
            return;
        }

        foreach (var box in boxes.EnumerateArray())
        {
            var boxKey = box.GetProperty("boxKey").GetString() ?? "";
            if (boxKey.Equals("hongmeng_box", StringComparison.OrdinalIgnoreCase))
            {
                if (box.GetProperty("weeklyOpenLimit").ValueKind == JsonValueKind.Null ||
                    box.GetProperty("weeklyOpenLimit").GetInt32() != 10)
                    report.AddError("run-ring-box", file, "hongmeng_box weeklyOpenLimit must be 10");
                if (box.GetProperty("guaranteeEvery").ValueKind == JsonValueKind.Null ||
                    box.GetProperty("guaranteeEvery").GetInt32() != 5)
                    report.AddError("run-ring-box", file, "hongmeng_box guaranteeEvery must be 5");
                var gKey = box.GetProperty("guaranteeItemKey").GetString() ?? "";
                if (!gKey.Equals("hongmeng_xianqi", StringComparison.OrdinalIgnoreCase))
                    report.AddError("run-ring-box", file, "hongmeng_box guaranteeItemKey must be hongmeng_xianqi");
            }
        }

        if (root.TryGetProperty("hongmengXianqi", out var xq))
        {
            if (xq.GetProperty("dailyUseLimit").GetInt32() != 1)
                report.AddError("run-ring-box", file, "hongmengXianqi.dailyUseLimit must be 1");
            if (!xq.GetProperty("itemKey").GetString()?.Equals("hongmeng_xianqi", StringComparison.OrdinalIgnoreCase) ?? true)
                report.AddError("run-ring-box", file, "hongmengXianqi.itemKey must be hongmeng_xianqi");
            ValidateExpTiers(xq.GetProperty("expPercentByLevel"), file, report);
        }

        if (!root.TryGetProperty("pools", out var pools)) return;
        var poolKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pool in pools.EnumerateArray())
        {
            var poolKey = pool.GetProperty("poolKey").GetString() ?? "";
            if (string.IsNullOrWhiteSpace(poolKey))
                report.AddError("run-ring-box", file, "poolKey required");
            else if (!poolKeys.Add(poolKey))
                report.AddError("run-ring-box", file, $"duplicate poolKey: {poolKey}");

            foreach (var entry in pool.GetProperty("entries").EnumerateArray())
            {
                var rewardType = entry.GetProperty("rewardType").GetString() ?? "item";
                if (ForbiddenRewardTypes.Contains(rewardType))
                {
                    report.AddError("run-ring-box", file, $"forbidden rewardType in active config: {rewardType}");
                    continue;
                }

                if (entry.GetProperty("weight").GetInt32() <= 0)
                    report.AddError("run-ring-box", file, $"weight must be > 0 in pool {poolKey}");
                var min = entry.GetProperty("minCount").GetInt32();
                var max = entry.GetProperty("maxCount").GetInt32();
                if (min <= 0 || max <= 0)
                    report.AddError("run-ring-box", file, $"minCount/maxCount must be > 0 in pool {poolKey}");
                if (max < min)
                    report.AddError("run-ring-box", file, $"maxCount < minCount in pool {poolKey}");

                if (rewardType == "item")
                {
                    var itemKey = entry.GetProperty("itemKey").GetString() ?? "";
                    if (!string.IsNullOrWhiteSpace(itemKey) && !known.Contains(itemKey))
                        report.AddError("run-ring-box", file, $"itemKey not found: {itemKey} in pool {poolKey}");
                }
            }
        }
    }

    private static void RequireItem(HashSet<string> known, string key, string file, DoctorReport report)
    {
        if (!known.Contains(key))
            report.AddError("run-ring-box", file, $"item not found in items.json: {key}");
    }

    private static void ValidateExpTiers(JsonElement tiers, string file, DoctorReport report)
    {
        var list = new List<(int Min, int Max)>();
        foreach (var t in tiers.EnumerateArray())
        {
            var min = t.GetProperty("minLevel").GetInt32();
            var max = t.GetProperty("maxLevel").GetInt32();
            if (min < 1)
                report.AddError("run-ring-box", file, "expPercent minLevel must be >= 1");
            if (max < min)
                report.AddError("run-ring-box", file, "expPercent maxLevel < minLevel");
            foreach (var (oMin, oMax) in list)
            {
                if (min <= oMax && max >= oMin)
                    report.AddError("run-ring-box", file, $"expPercent tiers overlap: [{min},{max}] vs [{oMin},{oMax}]");
            }
            list.Add((min, max));
        }
        if (list.Count == 0 || list.Min(x => x.Min) > 1)
            report.AddError("run-ring-box", file, "expPercentByLevel must cover level 1+");
    }
}
