using System.Globalization;
using System.Text.Json;
using Xiuxian.Game.Content.Models;
using Xiuxian.Game.Core.Equipment;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Kunlun;

internal static class KunlunTexts
{
    public const string NeedRegister = "请先【注册】";
    public const string CmdError = "❌指令错误";
    public const string NothingToDonate = "❌暂无可捐献的物品";
    public const string WeeklyAlready = "❌本周已领取昆仑山奖励";
}

internal sealed class KunlunDonationDailyState
{
    public string Date { get; set; } = "";
    public Dictionary<string, int> Counts { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

internal static class KunlunInternal
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static string TodayKey() => DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static string IsoWeekKey() =>
        $"{ISOWeek.GetYear(DateTime.UtcNow)}-W{ISOWeek.GetWeekOfYear(DateTime.UtcNow):D2}";

    public static KunlunDonationDailyState LoadDaily(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.KunlunDonationDailyJson))
            return new KunlunDonationDailyState();
        try
        {
            return JsonSerializer.Deserialize<KunlunDonationDailyState>(p.KunlunDonationDailyJson, JsonOpts)
                   ?? new KunlunDonationDailyState();
        }
        catch
        {
            return new KunlunDonationDailyState();
        }
    }

    public static void SaveDaily(PlayerEntity p, KunlunDonationDailyState state) =>
        p.KunlunDonationDailyJson = JsonSerializer.Serialize(state, JsonOpts);

    public static KunlunDonationDailyState EnsureDailyReset(PlayerEntity p)
    {
        var today = TodayKey();
        var state = LoadDaily(p);
        if (!string.Equals(state.Date, today, StringComparison.Ordinal))
        {
            state = new KunlunDonationDailyState { Date = today };
            SaveDaily(p, state);
        }
        return state;
    }

    public static string DailyEntryKey(string category, int listIndex) => $"{category}_{listIndex}";

    public static int EquipmentGradeRank(string grade)
    {
        var g = grade.Trim().ToUpperInvariant();
        if (g == "SSS") return 6;
        if (g == "SS") return 5;
        if (g == "S") return 4;
        return g switch
        {
            "C" => 1,
            "B" => 2,
            "A" => 3,
            "神" => 7,
            _ => grade.Contains('神', StringComparison.Ordinal) ? 7 : 1
        };
    }

    public static bool CanDonateEquipment(EquipEntry e, ZhengfaEquipmentData data, bool sOnly)
    {
        if (data.Equipped.ContainsValue(e.Id)) return false;
        if (e.Locked) return false;
        if (e.AffixTier > 0 || !string.IsNullOrEmpty(e.AffixLabel)) return false;
        var rank = EquipmentGradeRank(e.Grade);
        if (sOnly) return rank == 4;
        return rank < 4;
    }

    public static int FeathersForEquipment(EquipEntry e, KunlunDonationItemsConfigFile donation)
    {
        if (donation.EquipmentGradeFeathers.TryGetValue(e.Grade, out var f))
            return f;
        return donation.EquipmentGradeFeathers.GetValueOrDefault("C", 5);
    }

    public static IEnumerable<KunlunDonationEntryConfig> AllEntries(KunlunDonationCategoryConfig cat) =>
        cat.Pages.SelectMany(p => p.Entries);

    public static KunlunDonationEntryConfig? FindEntry(KunlunDonationCategoryConfig cat, int listIndex) =>
        AllEntries(cat).FirstOrDefault(e => e.ListIndex == listIndex);

    public static KunlunReputationTierConfig? ResolveTier(KunlunReputationRewardsConfigFile rep, int reputation)
    {
        foreach (var t in rep.Tiers.OrderByDescending(x => x.MinRep))
        {
            if (reputation >= t.MinRep && reputation <= t.MaxRep)
                return t;
        }
        return rep.Tiers.FirstOrDefault();
    }

    public static string FormatReputationLine(int reputation, KunlunReputationRewardsConfigFile rep)
    {
        var tier = ResolveTier(rep, reputation);
        var name = tier?.Name ?? "陌生";
        if (reputation >= rep.ReputationCap && tier?.Key == "legend")
            return $"声望[{reputation}/0] {name}";
        return $"声望[{reputation}/{rep.ReputationCap}] {name}";
    }
}
