using System.Text.Json;

namespace Xiuxian.Tools.Doctor;

internal static class BattlefieldConfigValidation
{
    public static void ValidateActive(JsonElement root, string file, string gameRoot, DoctorReport report, HashSet<string> itemKeys)
    {
        if (file.EndsWith("battlefield_rules.json", StringComparison.OrdinalIgnoreCase))
        {
            ValidateRules(root, file, report);
            return;
        }
        if (!file.EndsWith("battlefield_ranks.json", StringComparison.OrdinalIgnoreCase) &&
            !file.EndsWith("battlefield_rewards.json", StringComparison.OrdinalIgnoreCase) &&
            !file.EndsWith("battlefield_shop.json", StringComparison.OrdinalIgnoreCase) &&
            !file.EndsWith("battlefield_random_pools.json", StringComparison.OrdinalIgnoreCase))
            return;
        if (root.TryGetProperty("status", out var st) &&
            string.Equals(st.GetString(), "draft", StringComparison.OrdinalIgnoreCase))
            return;

        if (file.EndsWith("battlefield_ranks.json", StringComparison.OrdinalIgnoreCase))
            ValidateRanks(root, file, report);
        else if (file.EndsWith("battlefield_rewards.json", StringComparison.OrdinalIgnoreCase))
            ValidateRewards(root, file, report);
        else if (file.EndsWith("battlefield_shop.json", StringComparison.OrdinalIgnoreCase))
            ValidateShop(root, file, report, itemKeys);
        else if (file.EndsWith("battlefield_random_pools.json", StringComparison.OrdinalIgnoreCase))
            ValidatePools(root, file, report, itemKeys);
    }

    private static void ValidateRanks(JsonElement root, string file, DoctorReport report)
    {
        if (!root.TryGetProperty("ranks", out var ranks) || ranks.ValueKind != JsonValueKind.Array)
        {
            report.AddError("battlefield-ranks", file, "ranks array required");
            return;
        }
        var ids = new HashSet<int>();
        var order = 0;
        foreach (var r in ranks.EnumerateArray())
        {
            order++;
            if (!r.TryGetProperty("id", out var idEl) || idEl.ValueKind != JsonValueKind.Number)
            {
                report.AddError("battlefield-ranks", file, $"rank[{order}] missing id");
                continue;
            }
            var id = idEl.GetInt32();
            if (!ids.Add(id))
                report.AddError("battlefield-ranks", file, $"duplicate rank id={id}");
            if (id != order)
                report.AddError("battlefield-ranks", file, $"rank id sequence expected {order} got {id}");
            if (id <= 2 && r.TryGetProperty("weeklyRewardEligible", out var w) && w.GetBoolean())
                report.AddError("battlefield-ranks", file, $"rank {id} must not have weekly rewards");
            if (id <= 2 && r.TryGetProperty("seasonRewardEligible", out var s) && s.GetBoolean())
                report.AddError("battlefield-ranks", file, $"rank {id} must not have season rewards");
            if (id == 3 && r.TryGetProperty("seasonRewardEligible", out var se) && !se.GetBoolean())
                report.AddError("battlefield-ranks", file, "rank 3 elite must have season rewards");
        }
        if (ids.Count != 14)
            report.AddError("battlefield-ranks", file, $"expected 14 ranks, got {ids.Count}");
    }

    private static void ValidateRewards(JsonElement root, string file, DoctorReport report)
    {
        if (!root.TryGetProperty("rewardsByRankId", out var map))
            return;
        if (map.TryGetProperty("3", out var elite))
        {
            if (elite.TryGetProperty("weekly", out var w) && w.ValueKind == JsonValueKind.Object)
            {
                CheckRepMerit(w, file, "elite weekly", 50, 50, report);
            }
            if (elite.TryGetProperty("season", out var s) && s.ValueKind == JsonValueKind.Object)
            {
                CheckRepMerit(s, file, "elite season", 50, 50, report);
            }
        }
        foreach (var prop in map.EnumerateObject())
        {
            if (!int.TryParse(prop.Name, out var rid) || rid < 4) continue;
            if (!prop.Value.TryGetProperty("weekly", out var weekly) || weekly.ValueKind != JsonValueKind.Object)
                continue;
            if (!prop.Value.TryGetProperty("season", out var season) || season.ValueKind != JsonValueKind.Object)
                continue;
            var wRep = GetInt(weekly, "kunlunReputation");
            var wMerit = GetInt(weekly, "battlefieldMerit");
            var sRep = GetInt(season, "kunlunReputation");
            var sMerit = GetInt(season, "battlefieldMerit");
            if (wRep > 0 && sRep != wRep * 3)
                report.AddError("battlefield-rewards", file, $"rank {rid} season kunlunReputation must be weekly×3");
            if (wMerit > 0 && sMerit != wMerit * 3)
                report.AddError("battlefield-rewards", file, $"rank {rid} season battlefieldMerit must be weekly×3");
            if (season.TryGetProperty("inheritRankId", out var inh) && inh.ValueKind == JsonValueKind.Number)
            {
                var inhId = inh.GetInt32();
                if (inhId < 1 || inhId > 14)
                    report.AddError("battlefield-rewards", file, $"rank {rid} invalid inheritRankId={inhId}");
            }
        }
    }

    private static void CheckRepMerit(JsonElement b, string file, string label, int rep, int merit, DoctorReport report)
    {
        if (GetInt(b, "kunlunReputation") != rep)
            report.AddError("battlefield-rewards", file, $"{label} kunlunReputation must be {rep}");
        if (GetInt(b, "battlefieldMerit") != merit)
            report.AddError("battlefield-rewards", file, $"{label} battlefieldMerit must be {merit}");
    }

    private static int GetInt(JsonElement o, string name) =>
        o.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : 0;

    private static void ValidateRules(JsonElement root, string file, DoctorReport report)
    {
        if (root.TryGetProperty("status", out var st) &&
            string.Equals(st.GetString(), "draft", StringComparison.OrdinalIgnoreCase))
            return;
        if (GetInt(root, "meritPerPlayerKill") != 3)
            report.AddError("battlefield-rules", file, "meritPerPlayerKill must be 3");
        if (GetInt(root, "battleDurationMinutes") != 8)
            report.AddError("battlefield-rules", file, "battleDurationMinutes must be 8");
        if (GetInt(root, "weeklyMatchLimit") != 70)
            report.AddError("battlefield-rules", file, "weeklyMatchLimit must be 70");
        if (!root.TryGetProperty("schedule", out var sch) || sch.ValueKind != JsonValueKind.Object)
        {
            report.AddError("battlefield-rules", file, "schedule object required");
            return;
        }
        if (GetInt(sch, "slotIntervalMinutes") != 15)
            report.AddError("battlefield-rules", file, "schedule.slotIntervalMinutes must be 15");
        if (GetInt(sch, "dailyOpenHour") != 10 || GetInt(sch, "dailyCloseHour") != 22)
            report.AddError("battlefield-rules", file, "schedule open window must be 10:00-22:00");
        if (GetInt(sch, "lockBeforeStartMinutes") != 3)
            report.AddError("battlefield-rules", file, "lockBeforeStartMinutes must be 3");
        if (GetInt(sch, "ownTeamVisibleBeforeStartMinutes") != 3)
            report.AddError("battlefield-rules", file, "ownTeamVisibleBeforeStartMinutes must be 3");
        if (GetInt(sch, "enemyTeamVisibleBeforeStartMinutes") != 2)
            report.AddError("battlefield-rules", file, "enemyTeamVisibleBeforeStartMinutes must be 2");
        if (GetInt(sch, "moveBeforeStartMinutes") != 1)
            report.AddError("battlefield-rules", file, "moveBeforeStartMinutes must be 1");
        if (!root.TryGetProperty("afk", out var afk) || !afk.TryGetProperty("penalties", out var pens))
        {
            report.AddError("battlefield-rules", file, "afk.penalties required");
            return;
        }
        var p1 = pens.EnumerateArray().FirstOrDefault(e => GetInt(e, "strikeCount") == 1);
        var p2 = pens.EnumerateArray().FirstOrDefault(e => GetInt(e, "strikeCount") == 2);
        if (p1.ValueKind == JsonValueKind.Undefined || GetInt(p1, "extraMeritPenalty") != 200 || GetInt(p1, "banDays") != 1)
            report.AddError("battlefield-rules", file, "afk strike 1 must be -200 merit and ban 1 day");
        if (p2.ValueKind == JsonValueKind.Undefined || GetInt(p2, "extraMeritPenalty") != 500 || GetInt(p2, "banDays") != 7)
            report.AddError("battlefield-rules", file, "afk strike 2 must be -500 merit and ban 7 days");
        if (!root.TryGetProperty("ai", out var ai) || !ai.TryGetProperty("enabled", out var en) || !en.GetBoolean())
            report.AddError("battlefield-rules", file, "ai.enabled must be true");
        if (ai.TryGetProperty("powerVariancePercent", out var pv) && (pv.GetInt32() < 1 || pv.GetInt32() > 50))
            report.AddError("battlefield-rules", file, "ai.powerVariancePercent out of range");
        if (ai.TryGetProperty("rankDifficultyScale", out var scale))
        {
            for (var i = 1; i <= 14; i++)
            {
                if (!scale.TryGetProperty(i.ToString(), out _))
                    report.AddError("battlefield-rules", file, $"ai.rankDifficultyScale missing rank {i}");
            }
        }
    }

    private static void ValidateShop(JsonElement root, string file, DoctorReport report, HashSet<string> itemKeys)
    {
        if (!root.TryGetProperty("entries", out var entries)) return;
        var ids = new HashSet<int>();
        foreach (var e in entries.EnumerateArray())
        {
            if (e.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.Number)
            {
                var v = id.GetInt32();
                if (!ids.Add(v))
                    report.AddError("battlefield-shop", file, $"duplicate shop id={v}");
            }
            if (e.TryGetProperty("minRankId", out var mr) && mr.ValueKind == JsonValueKind.Number)
            {
                var rankId = mr.GetInt32();
                if (rankId < 1 || rankId > 14)
                    report.AddError("battlefield-shop", file, $"invalid minRankId={rankId}");
            }
        }
    }

    private static void ValidatePools(JsonElement root, string file, DoctorReport report, HashSet<string> itemKeys)
    {
        if (!root.TryGetProperty("pools", out var pools)) return;
        foreach (var p in pools.EnumerateObject())
        {
            foreach (var key in p.Value.EnumerateArray())
            {
                if (key.ValueKind == JsonValueKind.String)
                {
                    var k = key.GetString() ?? "";
                    if (!itemKeys.Contains(k))
                        report.AddError("battlefield-pool", file, $"pool {p.Name} itemKey {k} not found");
                }
            }
        }
    }
}
