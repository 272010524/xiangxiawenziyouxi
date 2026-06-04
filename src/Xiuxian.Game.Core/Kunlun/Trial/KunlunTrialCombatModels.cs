namespace Xiuxian.Game.Core.Kunlun.Trial;

public enum KunlunTrialParticipantPhase
{
    Waiting,
    Alive,
    Dead,
    Reviving,
    Moving,
    AfkControlled,
    Finished
}

public enum KunlunTrialOutcome
{
    Pending,
    SideAWins,
    SideBWins,
    Draw
}

public sealed class KunlunTrialCombatParticipant
{
    public string? WxId { get; set; }
    public bool IsAi { get; set; }
    public string DisplayName { get; set; } = "";
    public string Side { get; set; } = "A";
    public int Slot { get; set; } = 1;
    public long Hp { get; set; }
    public long MaxHp { get; set; }
    public long Attack { get; set; }
    public long Defense { get; set; }
    public KunlunTrialParticipantPhase Phase { get; set; } = KunlunTrialParticipantPhase.Waiting;
    public DateTimeOffset? ReviveEndsAt { get; set; }
    public DateTimeOffset? MoveEndsAt { get; set; }
    public DateTimeOffset? LastGlobalAttackAt { get; set; }
    public DateTimeOffset? LastBasicAttackAt { get; set; }
    public DateTimeOffset? LastEffectiveAttackAt { get; set; }
    public DateTimeOffset? EnteredBattleAt { get; set; }
    public bool AfkStrikeApplied { get; set; }
    public int PlayerKills { get; set; }
    public long DamageDealt { get; set; }
    public long DamageTaken { get; set; }
}

public sealed class KunlunTrialCombatInstance
{
    public required string TrialId { get; init; }
    public string Mode { get; set; } = "1v1";
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset? StartUtc { get; set; }
    public DateTimeOffset? EndUtc { get; set; }
    public bool Settled { get; set; }
    public KunlunTrialOutcome Outcome { get; set; } = KunlunTrialOutcome.Pending;
    public int TeamAKills { get; set; }
    public int TeamBKills { get; set; }
    public List<KunlunTrialCombatParticipant> Participants { get; set; } = [];
    public bool SkipStarProgression { get; set; }
}

public sealed class KunlunTrialMatchTicket
{
    public string? WxId { get; init; }
    public bool IsAi { get; init; }
    public required string Mode { get; init; }
    public DateTimeOffset QueuedAt { get; init; }
    public int TrialRankId { get; init; }
    public int PlayerLevel { get; init; }
}

public sealed class KunlunTrialRosterMember
{
    public string? WxId { get; init; }
    public bool IsAi { get; init; }
    public string Side { get; init; } = "A";
    public int Slot { get; init; } = 1;
    public int TrialRankId { get; init; } = 1;
    public int PlayerLevel { get; init; } = 1;
}

public sealed class KunlunTrialPendingMatch
{
    public required string TrialId { get; init; }
    public required string Mode { get; init; }
    public List<KunlunTrialRosterMember> Roster { get; set; } = [];
    public List<KunlunTrialMatchTicket> Tickets { get; set; } = [];
    public DateTimeOffset CreatedUtc { get; set; }
    public bool ReadyToEnter { get; set; } = true;
    public bool SkipStarProgression { get; set; }
}
