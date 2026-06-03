namespace Xiuxian.Game.Core.RunRing;

/// <summary>28B 配额类别 → 跑环任务池匹配。</summary>
public static class RunRingTaskCategories
{
    public const string SpeedToken = "speed_token";
    public const string DisturbPlayer = "disturb_player";
    public const string ExploreOnce = "explore_once";
    public const string RefineStone = "refine_stone";
    public const string DungeonToken = "dungeon_token";
    public const string XinfaCanjuan = "xinfa_canjuan";
    public const string UnidentifiedTreasure = "unidentified_treasure";
    public const string SpiritStonesSubmit = "spirit_stones_submit";
    public const string LingcaoXuantie = "lingcao_xuantie";
    public const string HerbMiningZoneMaterial = "herb_mining_zone_material";
    public const string Flowers = "flowers";
    public const string BoundTianjing = "bound_tianjing";
    public const string PillsOrEquipment = "pills_or_equipment";
    public const string AlchemyOnce = "alchemy_once";
    public const string ForgeOnce = "forge_once";
    public const string LifeSkillBooks = "life_skill_books";
    public const string MapTaofa = "map_taofa";
    public const string SubmitEquipmentByRealm = "submit_equipment_by_realm";
    public const string RandomDungeonRing = "random_dungeon_ring";

    public static string ResolveCategory(string taskType, string? itemKey, string? skillKey)
    {
        return taskType switch
        {
            RunRingTaskTypes.SubmitSpeedToken => SpeedToken,
            RunRingTaskTypes.DisturbOnce => DisturbPlayer,
            RunRingTaskTypes.ExploreOnce => ExploreOnce,
            RunRingTaskTypes.RefineOnce => RefineStone,
            RunRingTaskTypes.DungeonOnce => RandomDungeonRing,
            RunRingTaskTypes.MapTaofa => MapTaofa,
            RunRingTaskTypes.AlchemyOnce => AlchemyOnce,
            RunRingTaskTypes.ForgeOnce => ForgeOnce,
            RunRingTaskTypes.LifeSkillLevel => LifeSkillBooks,
            RunRingTaskTypes.SubmitBoundTianjing => BoundTianjing,
            RunRingTaskTypes.SubmitSpiritStones => SpiritStonesSubmit,
            RunRingTaskTypes.SubmitEquipmentByRealm => SubmitEquipmentByRealm,
            RunRingTaskTypes.SubmitEquipment => PillsOrEquipment,
            RunRingTaskTypes.SubmitItem => ResolveSubmitItem(itemKey),
            _ => taskType
        };
    }

    private static string ResolveSubmitItem(string? itemKey) => itemKey switch
    {
        "speed_token" => SpeedToken,
        "fubenlingpai" => DungeonToken,
        "xinfa_canjuan" => XinfaCanjuan,
        "weijianding_xianyuan" => UnidentifiedTreasure,
        "xianhua" => Flowers,
        "bound_tianjing_pack" => BoundTianjing,
        "life_skill_book_herb" or "life_skill_book_mine" or "life_skill_book_forge"
            or "life_skill_book_alchemy" or "life_skill_book_fishing" => LifeSkillBooks,
        "lingcao" or "xiancao" or "xuantie" => LingcaoXuantie,
        "zhuxueguo" or "dixinshen" or "shenge_fragment" or "tiandao_fragment" => HerbMiningZoneMaterial,
        "xilian_shi" => RefineStone,
        "pill_chupin_julong" or "pill_zhongpin_julong" or "pill_gaopin_julong" => PillsOrEquipment,
        _ => PillsOrEquipment
    };

    public static bool MatchesCategory(string category, string taskType, string? itemKey, string? skillKey) =>
        string.Equals(ResolveCategory(taskType, itemKey, skillKey), category, StringComparison.OrdinalIgnoreCase);
}
