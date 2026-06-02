using System.Text.Json;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Kunlun.Trial;

public sealed class KunlunTrialAuxState
{
    public int TrialRankId { get; set; } = 1;
    public int TrialStars { get; set; }
    public int TrialMerit { get; set; }
    public int DailyEntriesUsed { get; set; }
    public string DailyResetKey { get; set; } = "";
    public string? QueuedTrialId { get; set; }
    public string? MatchedTrialId { get; set; }
    public string? ActiveTrialId { get; set; }
    public string TrialMode { get; set; } = "1v1";
    public List<KunlunTrialRecordEntry> TrialRecords { get; set; } = [];
    public int TrialAfkCount { get; set; }
    public int GmTrialEntriesBonus { get; set; }
    public bool GmTrialUnlimited { get; set; }
    public bool EntryConsumed { get; set; }
    public bool CombatLocked { get; set; }
    public DateTimeOffset? QueuedAtUtc { get; set; }
}

public sealed class KunlunTrialRecordEntry
{
    public DateTimeOffset AtUtc { get; set; }
    public bool Won { get; set; }
    public int MyKills { get; set; }
    public int EnemyKills { get; set; }
    public long MyDamage { get; set; }
    public int MeritDelta { get; set; }
    public string Mode { get; set; } = "1v1";
    public bool WasAfk { get; set; }
}

public static class KunlunTrialStateHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static KunlunTrialAuxState Load(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.KunlunTrialJson) || p.KunlunTrialJson == "{}")
            return new KunlunTrialAuxState();
        try
        {
            return JsonSerializer.Deserialize<KunlunTrialAuxState>(p.KunlunTrialJson, JsonOpts) ?? new();
        }
        catch
        {
            return new KunlunTrialAuxState();
        }
    }

    public static void Save(PlayerEntity p, KunlunTrialAuxState s) =>
        p.KunlunTrialJson = JsonSerializer.Serialize(s, JsonOpts);

    public static void EnsureDailyReset(KunlunTrialAuxState aux, DateTimeOffset now, int resetHour)
    {
        var key = DailyKey(now, resetHour);
        if (aux.DailyResetKey == key) return;
        aux.DailyResetKey = key;
        aux.DailyEntriesUsed = 0;
    }

    public static string DailyKey(DateTimeOffset now, int resetHour)
    {
        var local = now.ToOffset(TimeSpan.FromHours(8));
        var d = local.Date;
        if (local.Hour < resetHour) d = d.AddDays(-1);
        return d.ToString("yyyy-MM-dd");
    }

    public static int DailyRemaining(KunlunTrialAuxState aux, int dailyLimit) =>
        Math.Max(0, dailyLimit + aux.GmTrialEntriesBonus - aux.DailyEntriesUsed);

    public static bool IsQueueOrMatchActive(KunlunTrialAuxState aux) =>
        !string.IsNullOrEmpty(aux.QueuedTrialId) || !string.IsNullOrEmpty(aux.MatchedTrialId);

    public static void PushRecord(KunlunTrialAuxState aux, KunlunTrialRecordEntry entry, int maxRecords = 30)
    {
        aux.TrialRecords.Insert(0, entry);
        if (aux.TrialRecords.Count > maxRecords)
            aux.TrialRecords.RemoveRange(maxRecords, aux.TrialRecords.Count - maxRecords);
    }
}
