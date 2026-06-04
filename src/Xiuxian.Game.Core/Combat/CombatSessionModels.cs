using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Core.Combat;

internal sealed class CombatSession
{
    public string WxId { get; set; } = "";
    public CombatMode Mode { get; set; }
    public long? PartyId { get; set; }
    public int DungeonId { get; set; }
    public List<string> ParticipantWxIds { get; set; } = [];
    public Dictionary<string, DungeonCombatant> Team { get; } = new(StringComparer.OrdinalIgnoreCase);
    public List<string> TurnActions { get; } = [];
    public int DungeonRound { get; set; }
    public string BossSkillName { get; set; } = "";
    public string BossSpecialSoulSkill { get; set; } = "";
    public string? PendingBossTargetWxId { get; set; }
    public double BossSkillPower { get; set; } = 1.0;
    public int BossSkillRotationIndex { get; set; }
    public bool MirrorFlowerBossNullifyThisRound { get; set; }
    public ExpeditionBossSkillPlan? PlannedBossSkill { get; set; }
    public int MapId { get; set; }
    public string? OpponentWxId { get; set; }
    public long? OpponentPlayerId { get; set; }
    public bool TargetWasRedName { get; set; }
    public long BetCrystals { get; set; }
    public long EnemyMp { get; set; }
    public long EnemyMaxMp { get; set; }
    public long PlayerHp { get; set; }
    public long PlayerMaxHp { get; set; }
    public long PlayerMp { get; set; }
    public long PlayerMaxMp { get; set; }
    public long EnemyHp { get; set; }
    public long EnemyMaxHp { get; set; }
    public long EnemyAtk { get; set; }
    public long EnemyDef { get; set; }
    public string EnemyName { get; set; } = "";
    public string? OpponentName { get; set; }
    public long OpponentPower { get; set; }
    public long RewardCult { get; set; }
    public long RewardStones { get; set; }
    public DateTimeOffset? FightEndsAt { get; set; }
    /// <summary>征伐副本开战时刻（通关耗时）。</summary>
    public DateTimeOffset? ExpeditionFightStartedAt { get; set; }
    public DateTimeOffset LastCommandAt { get; set; } = DateTimeOffset.MinValue;
    public DateTimeOffset LastBasicAttackAt { get; set; } = DateTimeOffset.MinValue;
    public Dictionary<string, DateTimeOffset> SkillCooldowns { get; } = new();
    public int RunRingMobLevel { get; set; }
    public string Flow { get; set; } = "normal";
    public int? FlowDungeonId { get; set; }
    public string? FlowCampaignKey { get; set; }
    public int BossIndex { get; set; }
    public bool BossSkillTriggered { get; set; }
    public bool PendingDodgeAttack { get; set; }
    public Dictionary<string, CombatRoundSnapshot> LastRoundSnapshot { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, CombatPassiveUseCount> PassiveUseCount { get; } = new(StringComparer.OrdinalIgnoreCase);
    public DateTimeOffset LastResourceRegenAt { get; set; } = DateTimeOffset.UtcNow;
}

internal sealed class DungeonCombatant
{
    public string WxId { get; set; } = "";
    public string Name { get; set; } = "";
    public long Hp { get; set; }
    public long MaxHp { get; set; }
    public long Mp { get; set; }
    public long MaxMp { get; set; }
    public long Soul { get; set; }
    public long MaxSoul { get; set; }
    public bool Dead { get; set; }
    public bool HasActedThisRound { get; set; }
    public bool DefendingThisRound { get; set; }
    public string? LastPrepLabel { get; set; }
    public string DomainKey { get; set; } = "";
    public string DomainName { get; set; } = "";
    public bool DomainActive { get; set; }
    public int PetrifyRoundsLeft { get; set; }
    public int BlindRoundsLeft { get; set; }
    public bool DodgeNextPlayerAttack { get; set; }
    public int CurseMarkStacks { get; set; }
    public int DomainAttackStacks { get; set; }
    public DateTimeOffset LastCommandAt { get; set; } = DateTimeOffset.MinValue;
    public DateTimeOffset LastBasicAttackAt { get; set; } = DateTimeOffset.MinValue;
    public Dictionary<string, DateTimeOffset> SkillCooldowns { get; } = new();
}
