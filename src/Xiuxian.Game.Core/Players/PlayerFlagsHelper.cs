using System.Text.Json;
using System.Text.Json.Serialization;
using Xiuxian.Game.Core.Conquest;
using Xiuxian.Game.Core.SpiritualRoot;
using Xiuxian.Infrastructure.Data.Entities;

namespace Xiuxian.Game.Core.Players;

public sealed class PlayerFlagsState
{
    public int SchemaVersion { get; set; } = 2;
    public bool AfkExtendedHours { get; set; }
    public bool IsGm { get; set; }
    public bool MarchChainActive { get; set; }
    public int MarchChainStep { get; set; }
    public string? LastChatId { get; set; }
    public string ShopDailyDate { get; set; } = "";
    public Dictionary<string, int> ShopDailyBuys { get; set; } = new();
    public int CharmValue { get; set; }
    public int CharmWeekFlowers { get; set; }
    public string CharmWeekKey { get; set; } = "";
    public string FlowerDailyDate { get; set; } = "";
    public int FlowersSentToday { get; set; }
    public string? XianNuMasterWxId { get; set; }
    public long XianNuContractPrice { get; set; }
    public string XianNuDailyDate { get; set; } = "";
    public int XianNu3v3Today { get; set; }
    public string Gender { get; set; } = "";
    public bool BasicRootChosen { get; set; }
    public bool NewbieGiftClaimed { get; set; }
    public bool TruceTokenActive { get; set; }
    public DateTimeOffset? TruceUntil { get; set; }
    public int HeavyWoundUntilUnix { get; set; }
    public DateTimeOffset? ArenaRespawnUntil { get; set; }
    /// <summary>mapId -> 探索度 0-100</summary>
    public Dictionary<string, int> MapExplorePercent { get; set; } = new();
    public HashSet<int> MapBossCleared { get; set; } = [];
    public string? TowerLastReplay { get; set; }
    public string EquipmentJson { get; set; } = "";
    public List<PvpEnemyEntry> Enemies { get; set; } = [];
    public long? BountyTargetUid { get; set; }
    public List<string> ZodiacOwned { get; set; } = [];
    public bool HireMercenaryReady { get; set; }
    public int MercenaryCharges { get; set; }
    public string? ActiveMercenary { get; set; }
    public long CurrencyBoostUntilUnix { get; set; }
    /// <summary>下次神兵锻造额外成功率（%），使用后清零。</summary>
    public int DivineForgeBonusPct { get; set; }
    /// <summary>通宝如意等临时增加的法宝槽位数（与 CurrencyBoostUntilUnix 同有效期）。</summary>
    public int TreasureBonusSlots { get; set; }
    public string ImageSignInDate { get; set; } = "";
    public int ImageSignInStreak { get; set; }
    public int ImageSignInTotal { get; set; }
    public bool HeavenlyBattleActive { get; set; }
    public long HeavenlyTitleUntilUnix { get; set; }
    public string? HeavenlyTitleKey { get; set; }
    public string? DivineWeaponKey { get; set; }
    public HashSet<string> SeenItemMediaKeys { get; set; } = [];
    public HashSet<string> SeenEquipmentMediaKeys { get; set; } = [];
    public HashSet<string> SeenBossMediaKeys { get; set; } = [];
    public ImmortalBabyState? ImmortalBaby { get; set; }
    public long? PendingPartyInviteId { get; set; }
    public long PendingPartyInviteAtUnix { get; set; }
    public Dictionary<string, int> DungeonClears { get; set; } = new();
    public long PendingDungeonRewardAtUnix { get; set; }
    /// <summary>祖神分支：creator=创世祖神，destroyer=灭世祖魔（361+）。</summary>
    public string? RealmBranch { get; set; }
    /// <summary>Lv.360 材料满足后待玩家选择祖神分支。</summary>
    public bool PendingAncestorChoice { get; set; }

    /// <summary>天机阁点数（🪐）。</summary>
    public int TianjiPoints { get; set; }

    /// <summary>天机阁限购记录：key 如 shop:12:2026-06-01。</summary>
    public Dictionary<string, int> TianjiPurchaseCounts { get; set; } = new();

    /// <summary>GM 面板属性修正（hp/atk/def/hit/dodge/crit/res/pot_* / potential）。</summary>
    public Dictionary<string, long> GmAttributeAdjustments { get; set; } = new();

    /// <summary>GM 战力加成（叠加在计算战力上）。</summary>
    public long GmCombatPowerBonus { get; set; }

    /// <summary>天机阁兑换的次数加成（与 GM 运维分离）。</summary>
    public Dictionary<string, int> TianjiRunBonuses { get; set; } = new();

    /// <summary>GM 副本次数/战场等额外次数（normal/hard/expedition_dungeon/battlefield/trial）。</summary>
    public Dictionary<string, int> GmRunCountAdjustments { get; set; } = new();

    /// <summary>GM 无限次数测试标记（同 GmRunCountAdjustments 键）。</summary>
    public HashSet<string> GmUnlimitedRuns { get; set; } = [];

    /// <summary>12 小时定时采药任务。</summary>
    public TimedLifeSkillState? TimedHerb { get; set; }

    /// <summary>12 小时定时挖矿任务。</summary>
    public TimedLifeSkillState? TimedMine { get; set; }

    /// <summary>钓鱼等级（GM 可改；钓鱼玩法收益接入待后续）。</summary>
    public int FishingLevel { get; set; } = 1;

    /// <summary>钓鱼经验（展示用，收益公式待后续）。</summary>
    public int FishingExp { get; set; }

    /// <summary>已通过 level_growth_rules 发放成长的最高等级（不追溯历史）。</summary>
    public int LevelGrowthAppliedUpTo { get; set; }

    /// <summary>等级成长累计战斗属性（与旧 level* 公式分离，避免双加）。</summary>
    public LevelGrowthBonusState? LevelGrowthBonuses { get; set; }

    /// <summary>征伐令基础（阶段 21A，存于 PlayerFlagsJson）。</summary>
    [JsonPropertyName("conquest")]
    public ConquestTokenState? Conquest { get; set; }

    /// <summary>灵根·技能运行时（阶段 27A，存于 PlayerFlagsJson）。</summary>
    [JsonPropertyName("spiritualRoot")]
    public SpiritualRootGameplayState? SpiritualRoot { get; set; }

    /// <summary>昆仑扩展心法等级（源初无上经、神魔观想法）。</summary>
    [JsonPropertyName("kunlunHeart")]
    public KunlunExtendedHeartMethodState? KunlunHeartMethods { get; set; }

    /// <summary>时间/空间果实计数与已激活被动。</summary>
    [JsonPropertyName("timeSpace")]
    public TimeSpacePlayerState? TimeSpace { get; set; }

    [JsonPropertyName("daoFruitBuffs")]
    public DaoFruitBuffState? DaoFruitBuffs { get; set; }

    /// <summary>跑环宝盒开箱与鸿蒙仙气（阶段 28C）。</summary>
    [JsonPropertyName("runRingBox")]
    public RunRing.RunRingBoxStateHelper.RunRingBoxState? RunRingBox { get; set; }

    /// <summary>征伐召唤兽临时战斗（阶段 21B，非永久宠物）。</summary>
    [JsonPropertyName("conquestBeast")]
    public ConquestBeastState? ConquestBeast { get; set; }

    [JsonPropertyName("kunlunRoom")]
    public KunlunCultivationRoomState? KunlunRoom { get; set; }
}

public sealed class KunlunCultivationRoomState
{
    public bool InRoom { get; set; }
    public int RoomSlot { get; set; } = 1;
    public DateTimeOffset? EnteredAtUtc { get; set; }
    public int PlannedHours { get; set; }
    public bool UsedDelayToken { get; set; }
    public string? DualPartnerWxId { get; set; }
    public string? DualInviteFromWxId { get; set; }
    public bool DualActive { get; set; }
    public int PartnerSettledHours { get; set; }
    public bool PartnerEndedEarly { get; set; }
}

public sealed class KunlunExtendedHeartMethodState
{
    public Dictionary<string, int> Levels { get; set; } = new();
}

public sealed class TimeSpacePlayerState
{
    public int TimeFruitCount { get; set; }
    public int SpaceFruitCount { get; set; }
    public bool HasHuisu { get; set; }
    public bool HasShenwei { get; set; }
}

public sealed class DaoFruitBuffState
{
    public long DoubleExpUntilUnix { get; set; }
    public int SoulCapBonus { get; set; }
}

public sealed class SpiritualRootGameplayState
{
    public string? BaseRoot { get; set; }
    public string? MutatedRoot { get; set; }
    public string ActiveRootType { get; set; } = "";
    public HashSet<string> LearnedSkills { get; set; } = [];
    public Dictionary<string, int> SkillLevels { get; set; } = new();
    public Dictionary<string, int> SkillExp { get; set; } = new();
    public int RootAptitude { get; set; }
    public DateTimeOffset? LastChangedAt { get; set; }
    public bool BaseRootLocked { get; set; }
}

public sealed class LevelGrowthBonusState
{
    public long Hp { get; set; }
    public long Attack { get; set; }
    public long Defense { get; set; }
    public long Hit { get; set; }
    public long Dodge { get; set; }
    public long Crit { get; set; }
    public long Resilience { get; set; }
}

public sealed class TimedLifeSkillState
{
    public string ActivityType { get; set; } = "";
    public int AreaId { get; set; }
    public int? SlotNo { get; set; }
    public long StartAtUnix { get; set; }
    public long EndAtUnix { get; set; }
    public bool Claimed { get; set; }
}

public sealed class ImmortalBabyState
{
    public bool Active { get; set; }
    public string Name { get; set; } = "";
    public string Gender { get; set; } = "";
    public string FatherWxId { get; set; } = "";
    public string MotherWxId { get; set; } = "";
    public string BornAt { get; set; } = "";
    public int Level { get; set; } = 1;
    public int Exp { get; set; }
    public int FamilyLevel { get; set; } = 1;
    public int FamilyExp { get; set; }
    public int Potential { get; set; }
    public int ResetCount { get; set; } = 1;
    public int PotConstitution { get; set; }
    public int PotStrength { get; set; }
    public int PotEndurance { get; set; }
    public int PotAgility { get; set; }
    public Dictionary<string, BabyEquipmentRef> Equipment { get; set; } = new();
}

public sealed class BabyEquipmentRef
{
    public string OwnerWxId { get; set; } = "";
    public int EquipmentId { get; set; }
}

public sealed class PvpEnemyEntry
{
    public string WxId { get; set; } = "";
    public long Uid { get; set; }
    public string Nick { get; set; } = "";
    public int KillCount { get; set; }
    public long LastAtUnix { get; set; }
}

public static class PlayerFlagsHelper
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };

    public static PlayerFlagsState Load(PlayerEntity p)
    {
        if (string.IsNullOrWhiteSpace(p.PlayerFlagsJson) || p.PlayerFlagsJson == "{}")
            return new PlayerFlagsState();
        try
        {
            var state = JsonSerializer.Deserialize<PlayerFlagsState>(p.PlayerFlagsJson, JsonOpts) ?? new();
            state.SchemaVersion = Math.Max(state.SchemaVersion, 2);
            return state;
        }
        catch { return new PlayerFlagsState(); }
    }

    public static void Save(PlayerEntity p, PlayerFlagsState s) =>
        p.PlayerFlagsJson = JsonSerializer.Serialize(s, JsonOpts);

    /// <summary>征伐入门门槛：旧版 BasicRootChosen 或 27A spiritualRoot 已选基础/变异。</summary>
    public static bool HasChosenBasicSpiritRoot(PlayerFlagsState flags) =>
        flags.BasicRootChosen ||
        SpiritualRootGameplayStateHelper.ActiveRootId(SpiritualRootGameplayStateHelper.Load(flags)) is not null;

    public static int GetMaxAfkHours(PlayerEntity p, int normal, int extended) =>
        Load(p).AfkExtendedHours ? extended : normal;

    public static bool IsGm(PlayerEntity p) => Load(p).IsGm;

    public static void SetGm(PlayerEntity p, bool isGm)
    {
        var s = Load(p);
        s.IsGm = isGm;
        Save(p, s);
    }
}
