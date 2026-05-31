namespace Xiuxian.Game.Core.Battlefield;

public sealed class BattlefieldParticipantSnapshot
{
    public int Slot { get; set; }
    public string? WxId { get; set; }
    public string DisplayName { get; set; } = "";
    public bool IsCaptain { get; set; }
    public bool IsAi { get; set; }
    public string RealmName { get; set; } = "";
    public long CombatPower { get; set; }
    public long Hp { get; set; }
    public long Spirit { get; set; }
    public long Soul { get; set; }
    public string Domain { get; set; } = "";
    public int BattlefieldRankId { get; set; }
    public string? ChatId { get; set; }
}

public sealed class BattlefieldTeamState
{
    public string Id { get; set; } = "";
    public string LeaderWxId { get; set; } = "";
    public string SlotKey { get; set; } = "";
    public List<BattlefieldTeamMember> Members { get; set; } = [];
    public bool Locked { get; set; }
    public string? Side { get; set; }
}

public sealed class BattlefieldTeamMember
{
    public int Slot { get; set; }
    public string? WxId { get; set; }
    public bool IsAi { get; set; }
    public BattlefieldParticipantSnapshot? Snapshot { get; set; }
}

public sealed class BattlefieldMatchInstance
{
    public string SlotKey { get; set; } = "";
    public DateTimeOffset StartUtc { get; set; }
    public BattlefieldTeamState TeamA { get; set; } = new();
    public BattlefieldTeamState TeamB { get; set; } = new();
    public bool Locked { get; set; }
    public bool AiFilled { get; set; }
}

public sealed class BattlefieldQueueEntry
{
    public string WxId { get; set; } = "";
    public long CombatPower { get; set; }
    public int BattlefieldRankId { get; set; }
    public int WinStreak { get; set; }
    public int LoseStreak { get; set; }
    public DateTimeOffset QueuedAt { get; set; }
    public string? ChatId { get; set; }
}
