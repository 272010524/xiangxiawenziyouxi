namespace Xiuxian.Game.Core.Battlefield;

public enum BattlefieldParticipantPhase
{
    Prepare,
    Moving,
    Alive,
    Dead,
    Reviving,
    AfkControlled,
    Finished,
    Settled
}

public enum BattlefieldCombatOutcome
{
    Pending,
    TeamAWins,
    TeamBWins
}

public sealed class BattlefieldCombatParticipant
{
    public string Key { get; set; } = "";
    public string Side { get; set; } = "";
    public int Slot { get; set; }
    public string? WxId { get; set; }
    public bool IsAi { get; set; }
    public string DisplayName { get; set; } = "";
    public long MaxHp { get; set; }
    public long Hp { get; set; }
    public long Spirit { get; set; }
    public long Soul { get; set; }
    public long Attack { get; set; }
    public long CombatPower { get; set; }
    public int BattlefieldRankId { get; set; }
    public BattlefieldParticipantPhase Phase { get; set; } = BattlefieldParticipantPhase.Prepare;
    public DateTimeOffset? MoveEndsAt { get; set; }
    public DateTimeOffset? ReviveEndsAt { get; set; }
    public DateTimeOffset? InvincibleUntil { get; set; }
    public DateTimeOffset? LastGlobalAttackAt { get; set; }
    public DateTimeOffset? LastBasicAttackAt { get; set; }
    public DateTimeOffset? LastEffectiveAttackAt { get; set; }
    public DateTimeOffset? EnteredBattleAt { get; set; }
    public bool EntryDeducted { get; set; }
    public bool AfkStrikeApplied { get; set; }
    public bool PendingReviveInvincibility { get; set; }
    public long DamageDealt { get; set; }
    public long DamageTaken { get; set; }
    public int PlayerKills { get; set; }
    public string? ChatId { get; set; }
}

public sealed class BattlefieldCombatInstance
{
    public string CombatId { get; set; } = "";
    public string SlotKey { get; set; } = "";
    public DateTimeOffset StartUtc { get; set; }
    public DateTimeOffset EndUtc { get; set; }
    public BattlefieldCombatOutcome Outcome { get; set; } = BattlefieldCombatOutcome.Pending;
    public bool Settled { get; set; }
    public int TeamAKills { get; set; }
    public int TeamBKills { get; set; }
    public List<BattlefieldCombatParticipant> Participants { get; set; } = [];
    public Dictionary<string, string> PendingReports { get; set; } = new(StringComparer.Ordinal);
}

public sealed class BattlefieldCombatAction
{
    public bool IsBasicAttack { get; init; }
    public string? SkillCommand { get; init; }
    public int? TargetSlot { get; init; }
}

public sealed class BattlefieldCombatSettlementLine
{
    public string WxId { get; set; } = "";
    public bool Won { get; set; }
    public int MeritBase { get; set; }
    public int MeritKills { get; set; }
    public int MeritAfkPenalty { get; set; }
    public int MeritTotal { get; set; }
    public int StarsDelta { get; set; }
    public bool IsWinMvp { get; set; }
    public bool IsLoseMvp { get; set; }
    public bool IsTopMvp { get; set; }
    public double OutputShare { get; set; }
    public double TankShare { get; set; }
    public bool WasAfk { get; set; }
    public string ReportText { get; set; } = "";
}
