using System.Text.Json;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.SpiritVein;

internal sealed class SpiritVeinPlayerState
{
    public string Day { get; set; } = "";
    public int AttemptsUsed { get; set; }
    public long CrystalTotal { get; set; }
    public string? OccupiedTier { get; set; }
    public int? OccupiedSlot { get; set; }
    public DateTimeOffset? LastCrystalTick { get; set; }
}

internal static class SpiritVeinStateHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static SpiritVeinPlayerState Load(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.SpiritVeinJson) || p.SpiritVeinJson == "{}")
            return new SpiritVeinPlayerState();
        try { return JsonSerializer.Deserialize<SpiritVeinPlayerState>(p.SpiritVeinJson, JsonOpts) ?? new(); }
        catch { return new SpiritVeinPlayerState(); }
    }

    public static void Save(PlayerEntity p, SpiritVeinPlayerState s) =>
        p.SpiritVeinJson = JsonSerializer.Serialize(s, JsonOpts);

    public static string TodayKey() => DateTime.UtcNow.AddHours(8).ToString("yyyy-MM-dd");

    public static void ResetDayIfNeeded(SpiritVeinPlayerState state)
    {
        var today = TodayKey();
        if (state.Day != today)
        {
            state.Day = today;
            state.AttemptsUsed = 0;
            state.CrystalTotal = 0;
            state.LastCrystalTick = null;
        }
    }

    public static int ContestHour() => DateTime.UtcNow.AddHours(8).Hour;
}
