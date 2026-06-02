namespace Xiuxian.Infrastructure.Data.Entities;

public sealed class PlayerEntity
{
    public long Id { get; set; }
    public required string WxId { get; set; }
    public string? NickName { get; set; }
    public int Level { get; set; } = 1;
    public string RealmName { get; set; } = "觉醒境";
    public long Cultivation { get; set; }
    public long SpiritStones { get; set; }
    public long SpiritCrystals { get; set; }
    public long BoundTianJing { get; set; }
    public long TianJing { get; set; }
    public int PotConstitution { get; set; }
    public int PotStrength { get; set; }
    public int PotEndurance { get; set; }
    public int PotAgility { get; set; }
    public int UnallocatedPotential { get; set; }
    public string? AfkType { get; set; }
    public int? AfkMapId { get; set; }
    public DateTimeOffset? AfkStartedAt { get; set; }
    public int CurrentMapId { get; set; } = 1;
    public int CaveLevel { get; set; } = 1;
    public int SpiritArrayLevel { get; set; } = 1;
    public int MineLevel { get; set; } = 1;
    public int MineExp { get; set; }
    public int HerbLevel { get; set; } = 1;
    public int HerbExp { get; set; }
    public int ForgeLevel { get; set; } = 1;
    public int ForgeExp { get; set; }
    public int AlchemyLevel { get; set; } = 1;
    public int AlchemyExp { get; set; }
    public int Energy { get; set; } = 100;
    public int CurrentMineAreaId { get; set; } = 1;
    public int CurrentHerbAreaId { get; set; } = 1;
    /// <summary>JSON: itemKey -> count</summary>
    public string InventoryJson { get; set; } = "{}";
    /// <summary>JSON: pillKey -> usedToday count</summary>
    public string PillDailyJson { get; set; } = "{}";
    public string? EquippedWeaponJson { get; set; }
    public string? EquippedArmorJson { get; set; }
    public int DungeonRunsToday { get; set; }
    public string? DungeonDailyDate { get; set; }
    public int? PendingDungeonId { get; set; }
    public string RunRingJson { get; set; } = "";
    public int RedName { get; set; }
    public int PotentialResets { get; set; } = 1;
    public string NascentSoulJson { get; set; } = "";
    public string XianYuanJson { get; set; } = "{}";
    public string? ExploreDailyDate { get; set; }
    public int ExploreCountToday { get; set; }
    public long? GuildId { get; set; }
    public string? GuildRole { get; set; }
    public int GuildContribution { get; set; }
    public string DailyJson { get; set; } = "";
    public string LundaoJson { get; set; } = "";
    public int LundaoScore { get; set; }
    public int TowerFloor { get; set; }
    public int TowerSweepToday { get; set; }
    public string? TowerDailyDate { get; set; }
    public string TreasuresJson { get; set; } = "";
    public int KunlunFeathers { get; set; }
    /// <summary>昆仑山声望（0～80000）。</summary>
    public int KunlunReputation { get; set; }
    /// <summary>JSON: categoryKey_listIndex -> donated today.</summary>
    public string KunlunDonationDailyJson { get; set; } = "{}";
    /// <summary>ISO week key e.g. 2026-W22 when weekly reward claimed.</summary>
    public string? KunlunWeeklyClaimIsoWeek { get; set; }
    public int BattlefieldRankId { get; set; } = 1;
    public int BattlefieldStage { get; set; } = 1;
    public int BattlefieldStars { get; set; } = 1;
    public int BattlefieldMerit { get; set; }
    public int SeasonBattlefieldMerit { get; set; }
    public string BattlefieldJson { get; set; } = "{}";
    /// <summary>昆仑试炼状态（与 BattlefieldJson 隔离）。</summary>
    public string KunlunTrialJson { get; set; } = "{}";
    public int MaxMapUnlocked { get; set; } = 1;
    public string CodexJson { get; set; } = "{}";
    public string PetsJson { get; set; } = "";
    public string? FishingDailyDate { get; set; }
    public int FishingCountToday { get; set; }
    public string? PartnerWxId { get; set; }
    public int PartnerBondLevel { get; set; } = 1;
    public int PartnerBondExp { get; set; }
    public string? PartnerSinceDate { get; set; }
    public string? PendingPartnerFromWxId { get; set; }
    public string ExpeditionJson { get; set; } = "";
    public bool InArena { get; set; }
    public long? PartyId { get; set; }
    public int Rank3v3Score { get; set; } = 1000;
    public string Rank3v3Json { get; set; } = "";
    public string HardDungeonJson { get; set; } = "";
    public string ExpeditionDungeonJson { get; set; } = "";
    public int? PendingHardDungeonId { get; set; }
    public long Insight { get; set; }
    public string HeartMethodsJson { get; set; } = "{}";
    public string SpiritVeinJson { get; set; } = "{}";
    public int FarmLevel { get; set; } = 1;
    public string FarmJson { get; set; } = "{}";
    public string? SpecializationKey { get; set; }
    public string SkillsJson { get; set; } = "{}";
    public string ConstitutionKey { get; set; } = "innate";
    public string ConstitutionJson { get; set; } = "{}";
    public string SpiritRootJson { get; set; } = "{}";
    public string DaoFruitJson { get; set; } = "{}";
    public string MentorshipJson { get; set; } = "{}";
    public string PlayerFlagsJson { get; set; } = "{}";
    public string CooldownsJson { get; set; } = "{}";
    public string XianqiJson { get; set; } = "{}";
    public string? NobilityKey { get; set; }
    public string? SpouseWxId { get; set; }
    public string ParadiseJson { get; set; } = "{}";
    public string EndgameJson { get; set; } = "{}";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
