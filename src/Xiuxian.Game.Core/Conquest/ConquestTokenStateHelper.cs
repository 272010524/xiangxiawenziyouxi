using System.Text.Json;
using Xiuxian.Game.Core.Players;

namespace Xiuxian.Game.Core.Conquest;

public sealed class ConquestTokenState
{
    public int TokenLevel { get; set; } = 1;
    public int UsesTowardNextLevel { get; set; }
    public int DailyUsed { get; set; }
    public string DailyResetKey { get; set; } = "";
    public List<ConquestRecordEntry> Records { get; set; } = [];
    public bool GmUnlimitedConquest { get; set; }
    public int GmDailyBonus { get; set; }
    public int MercenaryAvailable { get; set; }
    public int MercenaryCreatedToday { get; set; }
    public int MercenaryReceivedToday { get; set; }
    public List<ConquestMercenaryLot> MercenaryTokens { get; set; } = [];
}

public sealed class ConquestMercenaryLot
{
    public string FromPlayerId { get; set; } = "";
    public int Count { get; set; }
    public string CreatedAt { get; set; } = "";
    public string ExpiresAt { get; set; } = "";
    public bool Used { get; set; }
}

public sealed class ConquestRecordEntry
{
    public DateTimeOffset AtUtc { get; set; }
    public string Type { get; set; } = "";
    public int Count { get; set; } = 1;
    public int TokensConsumed { get; set; }
    public string RewardSummary { get; set; } = "";
}

public static class ConquestTokenStateHelper
{
    private const int MaxRecords = 50;
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static ConquestTokenState Load(PlayerFlagsState flags)
    {
        flags.Conquest ??= new ConquestTokenState();
        return flags.Conquest;
    }

    public static void EnsureDailyReset(ConquestTokenState s, DateTimeOffset now, int resetHour, bool expireMercenary)
    {
        var key = DailyKey(now, resetHour);
        if (s.DailyResetKey == key) return;
        s.DailyResetKey = key;
        s.DailyUsed = 0;
        s.MercenaryCreatedToday = 0;
        s.MercenaryReceivedToday = 0;
        if (expireMercenary)
        {
            s.MercenaryAvailable = 0;
            s.MercenaryTokens.Clear();
        }
    }

    public static string DailyKey(DateTimeOffset now, int resetHour)
    {
        var local = now.ToOffset(TimeSpan.FromHours(8));
        var d = local.Date;
        if (local.Hour < resetHour) d = d.AddDays(-1);
        return d.ToString("yyyy-MM-dd");
    }

    public static int DailyRemaining(ConquestTokenState s, int dailyLimit, bool unlimited) =>
        unlimited ? int.MaxValue : Math.Max(0, dailyLimit + s.GmDailyBonus - s.DailyUsed);

    public static void PushRecord(ConquestTokenState s, ConquestRecordEntry entry)
    {
        s.Records.Insert(0, entry);
        if (s.Records.Count > MaxRecords)
            s.Records.RemoveRange(MaxRecords, s.Records.Count - MaxRecords);
    }
}
