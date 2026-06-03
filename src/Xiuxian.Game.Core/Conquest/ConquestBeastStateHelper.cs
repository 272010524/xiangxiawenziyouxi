using Xiuxian.Game.Core.Players;

namespace Xiuxian.Game.Core.Conquest;

public sealed class ConquestBeastState
{
    public string? ActiveBattleId { get; set; }
    public List<ConquestBeastRecordEntry> Records { get; set; } = [];
    public string? LastBeastName { get; set; }
    public string? LastBattleAt { get; set; }
    public int AncestorDropWinsSincePity { get; set; }
    public List<ConquestAncestorDropRecord> AncestorDrops { get; set; } = [];
}

public sealed class ConquestAncestorDropRecord
{
    public DateTimeOffset AtUtc { get; set; }
    public string PartCn { get; set; } = "";
    public string Name { get; set; } = "";
    public int BagId { get; set; }
    public string Source { get; set; } = "";
}

public sealed class ConquestBeastRecordEntry
{
    public DateTimeOffset AtUtc { get; set; }
    public string BeastName { get; set; } = "";
    public bool Won { get; set; }
    public string RewardSummary { get; set; } = "";
    public long PlayerPower { get; set; }
    public long BeastPower { get; set; }
    public string Source { get; set; } = "";
}

public static class ConquestBeastStateHelper
{
    public const int MaxRecords = 10;

    public static ConquestBeastState Load(PlayerFlagsState flags)
    {
        flags.ConquestBeast ??= new ConquestBeastState();
        return flags.ConquestBeast;
    }

    public static void PushRecord(ConquestBeastState state, ConquestBeastRecordEntry entry)
    {
        state.Records.Insert(0, entry);
        if (state.Records.Count > MaxRecords)
            state.Records.RemoveRange(MaxRecords, state.Records.Count - MaxRecords);
        state.LastBeastName = entry.BeastName;
        state.LastBattleAt = entry.AtUtc.ToString("O");
        state.ActiveBattleId = null;
    }
}

public static class ConquestBeastConstants
{
    public const string RecordMercenaryBattle = "mercenary_beast";
    public const string RecordGmTest = "gm_beast";
    public const string SourceMercenary = "mercenary";
    public const string SourceGm = "gm";
    public const string SourceSummon = "zhengfa_summon";
}
