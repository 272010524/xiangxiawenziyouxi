namespace Xiuxian.Game.Core.RunRing;

public static class RunRingTaskTypes
{
    public const string SubmitItem = "submit_item";
    public const string SubmitSpiritStones = "submit_spirit_stones";
    public const string AfkLilian = "afk_lilian";
    public const string ExploreOnce = "explore_once";
    public const string AlchemyOnce = "alchemy_once";
    public const string ForgeOnce = "forge_once";
    public const string DungeonOnce = "dungeon_once";
    public const string MapTaofa = "map_taofa";
    public const string Free = "free";
    public const string RefineOnce = "refine_once";
    public const string LifeSkillLevel = "life_skill_level";
    public const string SubmitBoundTianjing = "submit_bound_tianjing";
    public const string SubmitEquipment = "submit_equipment";
    public const string SubmitEquipmentByRealm = "submit_equipment_by_realm";
    public const string SubmitSpeedToken = "submit_speed_token";
    public const string DisturbOnce = "disturb_once";

    public static readonly HashSet<string> Implemented =
    [
        SubmitItem, SubmitSpiritStones, AfkLilian, ExploreOnce, AlchemyOnce, ForgeOnce,
        DungeonOnce, MapTaofa, Free, RefineOnce, LifeSkillLevel, SubmitBoundTianjing,
        SubmitEquipment, SubmitEquipmentByRealm, SubmitSpeedToken, DisturbOnce
    ];
}
