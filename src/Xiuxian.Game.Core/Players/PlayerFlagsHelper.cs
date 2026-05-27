using System.Text.Json;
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
