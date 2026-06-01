using Xiuxian.Game.Abstractions.Admin;
using Xiuxian.Game.Content.Models;

namespace Xiuxian.Game.Content.Admin;

/// <summary>玩法 JSON 文件名 → 中文名 + 强类型 DTO。</summary>
public static class GameConfigTypeRegistry
{
    private static readonly IReadOnlyDictionary<string, (string DisplayName, Type ModelType)> Entries =
        new Dictionary<string, (string, Type)>(StringComparer.OrdinalIgnoreCase)
        {
            ["realms.json"] = ("境界体系", typeof(RealmsConfigFile)),
            ["maps.json"] = ("地图与场景", typeof(MapsConfigFile)),
            ["exp_levels.json"] = ("经验曲线", typeof(ExpLevelsConfigFile)),
            ["life_skills.json"] = ("生活技能", typeof(LifeSkillsConfigFile)),
            ["mining_areas.json"] = ("采矿区域", typeof(GatheringAreasFile)),
            ["herb_areas.json"] = ("采药区域", typeof(GatheringAreasFile)),
            ["items.json"] = ("物品定义", typeof(ItemsConfigFile)),
            ["alchemy_recipes.json"] = ("炼丹配方", typeof(AlchemyRecipesFile)),
            ["forge_recipes.json"] = ("炼器配方", typeof(ForgeRecipesFile)),
            ["forge_tiers.json"] = ("炼器品阶", typeof(ForgeTiersConfigFile)),
            ["ore_shop.json"] = ("矿石商店", typeof(OreShopConfigFile)),
            ["world_boss.json"] = ("世界首领", typeof(WorldBossConfigFile)),
            ["dungeons.json"] = ("副本配置", typeof(DungeonsConfigFile)),
            ["run_ring.json"] = ("跑环任务", typeof(RunRingConfigFile)),
            ["nascent_soul.json"] = ("元婴系统", typeof(NascentSoulConfigFile)),
            ["xianyuan.json"] = ("仙缘", typeof(XianYuanConfigFile)),
            ["guild.json"] = ("宗门基础", typeof(GuildConfigFile)),
            ["daily_tasks.json"] = ("日常任务", typeof(DailyTasksConfigFile)),
            ["lundao.json"] = ("论道", typeof(LundaoConfigFile)),
            ["zhenwo_tower.json"] = ("镇魔塔", typeof(ZhenwoTowerConfigFile)),
            ["treasures.json"] = ("宝物", typeof(TreasuresConfigFile)),
            ["kunlun.json"] = ("昆仑", typeof(KunlunConfigFile)),
            ["kunlun_donation_items.json"] = ("昆仑山捐献", typeof(KunlunDonationItemsConfigFile)),
            ["kunlun_exchange_shop.json"] = ("昆仑山兑换", typeof(KunlunExchangeShopConfigFile)),
            ["kunlun_reputation_rewards.json"] = ("昆仑山声望奖励", typeof(KunlunReputationRewardsConfigFile)),
            ["battlefield_ranks.json"] = ("征伐战场段位", typeof(BattlefieldRanksConfigFile)),
            ["battlefield_rewards.json"] = ("征伐战场奖励", typeof(BattlefieldRewardsConfigFile)),
            ["battlefield_shop.json"] = ("战功阁", typeof(BattlefieldShopConfigFile)),
            ["battlefield_random_pools.json"] = ("征伐战场随机池", typeof(BattlefieldRandomPoolsConfigFile)),
            ["battlefield_rules.json"] = ("征伐战场规则", typeof(BattlefieldRulesConfigFile)),
            ["codex.json"] = ("图鉴", typeof(CodexConfigFile)),
            ["pets.json"] = ("灵宠", typeof(PetsConfigFile)),
            ["fishing.json"] = ("钓鱼", typeof(FishingConfigFile)),
            ["expedition.json"] = ("远征", typeof(ExpeditionConfigFile)),
            ["arena.json"] = ("竞技场", typeof(ArenaConfigFile)),
            ["partner.json"] = ("道侣", typeof(PartnerConfigFile)),
            ["hard_dungeons.json"] = ("困难副本", typeof(HardDungeonsConfigFile)),
            ["rank_3v3.json"] = ("3v3 排位", typeof(Rank3v3ConfigFile)),
            ["heart_methods.json"] = ("心法", typeof(HeartMethodsConfigFile)),
            ["cave_config.json"] = ("洞府基础配置", typeof(CaveConfigFile)),
            ["spirit_veins.json"] = ("灵脉争夺", typeof(SpiritVeinsConfigFile)),
            ["cave_garden.json"] = ("洞府灵园", typeof(CaveGardenConfigFile)),
            ["specialization.json"] = ("专精", typeof(SpecializationConfigFile)),
            ["constitution.json"] = ("体质", typeof(ConstitutionConfigFile)),
            ["spirit_roots.json"] = ("灵根", typeof(SpiritRootsConfigFile)),
            ["dao_fruits.json"] = ("道果", typeof(DaoFruitsConfigFile)),
            ["mentorship.json"] = ("师徒", typeof(MentorshipConfigFile)),
            ["equipment_refine.json"] = ("装备精炼", typeof(EquipmentRefineConfigFile)),
            ["cooldowns.json"] = ("冷却与仙器", typeof(CooldownsConfigFile)),
            ["nobility.json"] = ("爵位", typeof(NobilityConfigFile)),
            ["paradise.json"] = ("洞天福地", typeof(ParadiseConfigFile)),
            ["endgame.json"] = ("终局玩法", typeof(EndgameConfigFile)),
            ["shop.json"] = ("商店", typeof(ShopConfigFile)),
            ["charm.json"] = ("魅力", typeof(CharmConfigFile)),
            ["xiannu.json"] = ("仙奴", typeof(XianNuConfigFile)),
            ["guild_war.json"] = ("仙盟战", typeof(GuildWarConfigFile)),
            ["hard_maps.json"] = ("困难地图", typeof(HardMapsConfigFile)),
            ["equipment_sets.json"] = ("套装", typeof(EquipmentSetsConfigFile)),
            ["divine_weapons.json"] = ("神兵", typeof(DivineWeaponsConfigFile)),
            ["zodiac.json"] = ("生肖", typeof(ZodiacConfigFile)),
            ["economy.json"] = ("经济参数", typeof(EconomyConfigFile)),
            ["heavenly_court.json"] = ("天庭战", typeof(HeavenlyCourtConfigFile)),
            ["trade_market.json"] = ("交易市场", typeof(TradeMarketConfigFile)),
            ["commands.json"] = ("指令注册表", typeof(CommandsConfigFile)),
            ["activity_schedule.json"] = ("游戏日历(广播+日常提醒)", typeof(ActivityScheduleConfigFile)),
            ["text_templates.json"] = ("统一文案模板", typeof(TextTemplatesConfigFile)),
            ["realm_levels.json"] = ("境界展示", typeof(RealmLevelsConfigFile)),
            ["realm_exp_curve.json"] = ("境界经验曲线", typeof(RealmExpCurveConfigFile)),
            ["realm_ascension_requirements.json"] = ("境界突破材料", typeof(RealmAscensionRequirementsConfigFile)),
        };

    private static readonly Dictionary<string, string> ExtraDisplayNames = new(StringComparer.OrdinalIgnoreCase);

    public static bool TryGet(string fileName, out string displayName, out Type modelType)
    {
        if (Entries.TryGetValue(fileName, out var e))
        {
            displayName = e.DisplayName;
            modelType = e.ModelType;
            return true;
        }

        displayName = fileName;
        modelType = typeof(object);
        return false;
    }

    public static string GetDisplayName(string fileName)
    {
        if (Entries.TryGetValue(fileName, out var e))
            return e.DisplayName;
        return ExtraDisplayNames.TryGetValue(fileName, out var dn) ? dn : fileName;
    }

    public static IReadOnlyDictionary<string, (string DisplayName, Type ModelType)> All => Entries;
}
