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
            ["run_ring_boxes.json"] = ("跑环宝盒", typeof(RunRingBoxesConfigFile)),
            ["run_ring_task_quotas.json"] = ("跑环任务配额", typeof(RunRingTaskQuotasConfigFile)),
            ["nascent_soul.json"] = ("元婴系统", typeof(NascentSoulConfigFile)),
            ["nascent_explore.json"] = ("元婴探索地图", typeof(NascentExploreConfigFile)),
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
            ["tianji_shop.json"] = ("天机阁商店", typeof(TianjiShopConfigFile)),
            ["equipment_realms.json"] = ("普通装备·境界带", typeof(EquipmentRealmsConfigFile)),
            ["equipment_grade_rates.json"] = ("普通装备·评级概率", typeof(EquipmentGradeRatesConfigFile)),
            ["equipment_forge_rules.json"] = ("普通装备·锻造规则", typeof(EquipmentForgeRulesConfigFile)),
            ["equipment_stat_caps.json"] = ("普通装备·属性上限", typeof(EquipmentStatCapsConfigFile)),
            ["equipment_power_formula.json"] = ("普通装备·战力公式", typeof(EquipmentPowerFormulaConfigFile)),
            ["equipment_name_pools.json"] = ("普通装备·名称池(回退)", typeof(EquipmentNamePoolsConfigFile)),
            ["equipment_name_pools_by_level.json"] = ("普通装备·等级段名称池", typeof(EquipmentNamePoolsByLevelConfigFile)),
            ["level_growth_rules.json"] = ("等级成长规则", typeof(LevelGrowthRulesConfigFile)),
            ["conquest_ancestor_set_name_pools.json"] = ("征伐祖神套装名称(草案)", typeof(ConquestAncestorSetNamePoolsConfigFile)),
            ["conquest_ancestor_set_rules.json"] = ("征伐祖神套装掉落", typeof(ConquestAncestorSetRulesConfigFile)),
            ["expedition_dungeons.json"] = ("征伐副本", typeof(ExpeditionDungeonsConfigFile)),
            ["equipment_wash_rules.json"] = ("装备洗练规则(草案)", typeof(EquipmentWashRulesConfigFile)),
            ["equipment_refine_rules.json"] = ("装备熔炼规则(草案)", typeof(EquipmentRefineRulesConfigFile)),
            ["equipment_enchant_rules.json"] = ("装备附灵规则(草案)", typeof(EquipmentEnchantRulesConfigFile)),
            ["equipment_transfer_rules.json"] = ("装备移灵规则(草案)", typeof(EquipmentTransferRulesConfigFile)),
            ["equipment_set_reforge_rules.json"] = ("套装重铸规则", typeof(EquipmentSetReforgeRulesConfigFile)),
            ["artifact_forge_rules.json"] = ("仙器锻造规则", typeof(ArtifactForgeRulesConfigFile)),
            ["artifact_growth_rules.json"] = ("仙器成长规则", typeof(ArtifactGrowthRulesConfigFile)),
            ["artifact_set_rules.json"] = ("仙器套装规则(草案)", typeof(ArtifactSetRulesConfigFile)),
            ["artifact_set_effects.json"] = ("仙器套装效果(草案)", typeof(ArtifactSetEffectsConfigFile)),
            ["conquest_token_rules.json"] = ("征伐令规则", typeof(ConquestTokenRulesConfigFile)),
            ["conquest_token_leveling.json"] = ("征伐令升阶", typeof(ConquestTokenLevelingConfigFile)),
            ["conquest_token_reward_bonus.json"] = ("征伐令奖励经验贡献(草案)", typeof(ConquestTokenRewardBonusConfigFile)),
            ["conquest_beast_participation_rules.json"] = ("召唤兽参与战斗(草案)", typeof(ConquestBeastParticipationRulesConfigFile)),
            ["conquest_beast_rules.json"] = ("征伐召唤兽战斗", typeof(ConquestBeastRulesConfigFile)),
            ["conquest_sweep_rewards.json"] = ("征伐扫荡奖励", typeof(ConquestSweepRewardsConfigFile)),
            ["conquest_beast_pools.json"] = ("征伐召唤兽池(草案)", typeof(ConquestBeastPoolsConfigFile)),
            ["conquest_drop_pools.json"] = ("征伐掉落池(草案)", typeof(ConquestDropPoolsConfigFile)),
            ["kunlun_trial_ranks.json"] = ("昆仑试炼段位", typeof(KunlunTrialRanksConfigFile)),
            ["kunlun_trial_rules.json"] = ("昆仑试炼规则", typeof(KunlunTrialRulesConfigFile)),
            ["kunlun_cultivation_room.json"] = ("昆仑修炼室", typeof(KunlunCultivationRoomConfigFile)),
            ["spiritual_roots.json"] = ("灵根体系(27A)", typeof(SpiritualRootsGameplayConfigFile)),
            ["spiritual_root_skills.json"] = ("灵根技能与神技(27A)", typeof(SpiritualRootSkillsConfigFile)),
            ["spiritual_root_restraints.json"] = ("灵根克制(27A)", typeof(SpiritualRootRestraintsConfigFile)),
            ["spiritual_skill_progression.json"] = ("技能熟练度(27A)", typeof(SpiritualSkillProgressionConfigFile)),
            ["spiritual_skill_costs.json"] = ("技能灵力消耗(27A)", typeof(SpiritualSkillCostsConfigFile)),
            ["domain_definitions.json"] = ("领域定义(草案)", typeof(DomainDefinitionsConfigFile)),
            ["domain_restrictions.json"] = ("领域灵根限制(草案)", typeof(DomainRestrictionsConfigFile)),
            ["domain_effects.json"] = ("领域战斗效果", typeof(DomainEffectsConfigFile)),
            ["domain_heart_method_requirements.json"] = ("领域心法要求(草案)", typeof(DomainHeartMethodRequirementsConfigFile)),
            ["kunlun_heart_method_extended.json"] = ("昆仑扩展心法", typeof(KunlunHeartMethodExtendedConfigFile)),
            ["dao_fruit_pools.json"] = ("道果奖池(草案)", typeof(DaoFruitPoolsConfigFile)),
            ["time_space_powers.json"] = ("时间空间之力(草案)", typeof(TimeSpacePowersConfigFile)),
            ["resource_energy_rules.json"] = ("精力灵力魂力(草案)", typeof(ResourceEnergyRulesConfigFile)),
            ["run_ring_v2_rules.json"] = ("跑环2.0规则(草案)", typeof(RunRingV2RulesDraftConfigFile)),
            ["run_ring_v2_task_quotas.json"] = ("跑环2.0任务配额(草案)", typeof(RunRingV2TaskQuotasDraftConfigFile)),
            ["run_ring_v2_rewards.json"] = ("跑环2.0收益(草案)", typeof(RunRingV2RewardsDraftConfigFile)),
            ["run_ring_v2_boxes.json"] = ("跑环2.0宝盒(草案)", typeof(RunRingV2BoxesDraftConfigFile)),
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

        displayName = FallbackDisplayName(fileName);
        modelType = typeof(object);
        return false;
    }

    public static string GetDisplayName(string fileName)
    {
        if (Entries.TryGetValue(fileName, out var e))
            return e.DisplayName;
        if (ExtraDisplayNames.TryGetValue(fileName, out var dn))
            return dn;
        return FallbackDisplayName(fileName);
    }

    /// <summary>未注册文件：避免列表直接显示英文文件名。</summary>
    private static string FallbackDisplayName(string fileName)
    {
        var stem = Path.GetFileNameWithoutExtension(fileName);
        if (string.IsNullOrWhiteSpace(stem))
            return "未知配置";
        var parts = stem.Split('_', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var cn = string.Join('·', parts.Select(TranslateToken));
        return $"{cn}（未注册）";
    }

    private static string TranslateToken(string token) => token.ToLowerInvariant() switch
    {
        "equipment" => "装备",
        "artifact" => "仙器",
        "conquest" => "征伐",
        "kunlun" => "昆仑",
        "realm" => "境界",
        "rules" => "规则",
        "forge" => "锻造",
        "wash" => "洗练",
        "refine" => "精炼",
        "enchant" => "附灵",
        "transfer" => "移灵",
        "drop" => "掉落",
        "beast" => "召唤兽",
        "token" => "令牌",
        "trial" => "试炼",
        "ranks" => "段位",
        "cultivation" => "修炼",
        "room" => "室",
        "set" => "套装",
        "effects" => "效果",
        "growth" => "成长",
        "pools" => "池",
        "rates" => "概率",
        "caps" => "上限",
        "formula" => "公式",
        "realms" => "境界",
        "name" => "名称",
        "stat" => "属性",
        "power" => "战力",
        "shop" => "商店",
        "dungeons" => "副本",
        _ => token
    };

    public static IReadOnlyDictionary<string, (string DisplayName, Type ModelType)> All => Entries;
}
