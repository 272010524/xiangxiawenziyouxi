using System.Text.Json;
using Xiuxian.Game.Content;
using Xiuxian.Game.Content.Models;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Daily;

internal static class DailyStateHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static DailyState Load(PlayerEntity p, GameConfigStore config)
    {
        var today = Today();
        DailyState state;
        if (string.IsNullOrWhiteSpace(p.DailyJson))
            state = new DailyState { Date = today };
        else
        {
            try { state = JsonSerializer.Deserialize<DailyState>(p.DailyJson, JsonOpts) ?? new(); }
            catch { state = new DailyState(); }
        }
        if (state.Date != today)
        {
            state = new DailyState { Date = today };
            foreach (var t in config.DailyTasks.Tasks)
                state.Progress[t.Key] = 0;
            state.ClaimedMilestones.Clear();
        }
        return state;
    }

    public static void Save(PlayerEntity p, DailyState state) =>
        p.DailyJson = JsonSerializer.Serialize(state, JsonOpts);

    public static int TotalPoints(DailyState state, GameConfigStore config)
    {
        var total = 0;
        foreach (var t in config.DailyTasks.Tasks)
        {
            var c = state.Progress.GetValueOrDefault(t.Key);
            var capped = Math.Min(c, t.MaxCount);
            total += capped * t.PointsEach;
        }
        return total;
    }

    public static string Today() => DateTime.UtcNow.ToString("yyyy-MM-dd");

    internal sealed class DailyState
    {
        public string Date { get; set; } = "";
        public Dictionary<string, int> Progress { get; set; } = new();
        public List<int> ClaimedMilestones { get; set; } = [];
    }
}
