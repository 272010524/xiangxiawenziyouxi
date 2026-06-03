using System.Text.Json;
using Xiuxian.Game.Core.Players;

namespace Xiuxian.Game.Core.RunRing;

public static class RunRingBoxStateHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static RunRingBoxState Load(PlayerFlagsState flags) =>
        flags.RunRingBox ?? new RunRingBoxState();

    public static void Save(PlayerFlagsState flags, RunRingBoxState state) =>
        flags.RunRingBox = state;

    public static void EnsureWeek(RunRingBoxState state)
    {
        var wk = GetWeekKey();
        if (state.WeeklyResetKey == wk) return;
        state.WeeklyResetKey = wk;
        state.WeeklyHongmengOpened = 0;
    }

    public static void EnsureDaily(RunRingBoxState state)
    {
        var day = GetDayKey();
        if (state.HongmengXianqiDailyResetKey == day) return;
        state.HongmengXianqiDailyResetKey = day;
        state.HongmengXianqiDailyUsed = false;
    }

    public static void AddRecord(RunRingBoxState state, string line)
    {
        state.Records.Insert(0, line);
        if (state.Records.Count > 10)
            state.Records.RemoveRange(10, state.Records.Count - 10);
    }

    public static string GetWeekKey()
    {
        var cn = DateTime.UtcNow.AddHours(8);
        return $"{cn.Year}-W{System.Globalization.ISOWeek.GetWeekOfYear(cn):D2}";
    }

    public static string GetDayKey()
    {
        var cn = DateTime.UtcNow.AddHours(8);
        return cn.ToString("yyyy-MM-dd");
    }

    public sealed class RunRingBoxState
    {
        public int WeeklyHongmengOpened { get; set; }
        public string WeeklyResetKey { get; set; } = "";
        public int HongmengGuaranteeCounter { get; set; }
        public bool HongmengXianqiDailyUsed { get; set; }
        public string HongmengXianqiDailyResetKey { get; set; } = "";
        public List<string> Records { get; set; } = [];
    }
}
