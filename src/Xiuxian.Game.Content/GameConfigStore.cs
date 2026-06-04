using System.Text.Json;
using Microsoft.Extensions.Logging;
using Xiuxian.Game.Content.Models;
using Xiuxian.Infrastructure.Paths;

namespace Xiuxian.Game.Content;

public sealed class GameConfigStore
{
    private readonly DataPaths _paths;
    private readonly ILogger<GameConfigStore> _logger;
    private readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };

    public RealmsConfigFile Realms { get; private set; } = new();
    public MapsConfigFile Maps { get; private set; } = new();
    public ExpLevelsConfigFile ExpLevels { get; private set; } = new();
    public LifeSkillsConfigFile LifeSkills { get; private set; } = new();
    public GatheringAreasFile Mining { get; private set; } = new();
    public GatheringAreasFile Herbs { get; private set; } = new();
    public ItemsConfigFile Items { get; private set; } = new();
    public AlchemyRecipesFile Alchemy { get; private set; } = new();
    public ForgeRecipesFile Forge { get; private set; } = new();
    public ForgeTiersConfigFile ForgeTiers { get; private set; } = new();
    public OreShopConfigFile OreShop { get; private set; } = new();
    public WorldBossConfigFile WorldBoss { get; private set; } = new();
    public DungeonsConfigFile Dungeons { get; private set; } = new();
    public RunRingConfigFile RunRing { get; private set; } = new();
    public RunRingBoxesConfigFile RunRingBoxes { get; private set; } = new();
    public RunRingTaskQuotasConfigFile RunRingTaskQuotas { get; private set; } = new();
    public NascentSoulConfigFile NascentSoul { get; private set; } = new();
    public NascentExploreConfigFile NascentExplore { get; private set; } = new();
    public XianYuanConfigFile XianYuan { get; private set; } = new();
    public GuildConfigFile Guild { get; private set; } = new();
    public DailyTasksConfigFile DailyTasks { get; private set; } = new();
    public LundaoConfigFile Lundao { get; private set; } = new();
    public ZhenwoTowerConfigFile ZhenwoTower { get; private set; } = new();
    public TreasuresConfigFile Treasures { get; private set; } = new();
    public KunlunConfigFile Kunlun { get; private set; } = new();
    public KunlunDonationItemsConfigFile KunlunDonation { get; private set; } = new();
    public KunlunExchangeShopConfigFile KunlunExchangeShop { get; private set; } = new();
    public KunlunReputationRewardsConfigFile KunlunReputationRewards { get; private set; } = new();
    public BattlefieldRanksConfigFile BattlefieldRanks { get; private set; } = new();
    public BattlefieldRewardsConfigFile BattlefieldRewards { get; private set; } = new();
    public BattlefieldShopConfigFile BattlefieldShop { get; private set; } = new();
    public BattlefieldRandomPoolsConfigFile BattlefieldRandomPools { get; private set; } = new();
    public BattlefieldRulesConfigFile BattlefieldRules { get; private set; } = new();
    public CodexConfigFile Codex { get; private set; } = new();
    public PetsConfigFile Pets { get; private set; } = new();
    public FishingConfigFile Fishing { get; private set; } = new();
    public ExpeditionConfigFile Expedition { get; private set; } = new();
    public ArenaConfigFile Arena { get; private set; } = new();
    public PartnerConfigFile Partner { get; private set; } = new();
    public HardDungeonsConfigFile HardDungeons { get; private set; } = new();
    public ExpeditionDungeonsConfigFile ExpeditionDungeons { get; private set; } = new();
    public Rank3v3ConfigFile Rank3v3 { get; private set; } = new();
    public HeartMethodsConfigFile HeartMethods { get; private set; } = new();
    public CaveConfigFile Cave { get; private set; } = new();
    public SpiritVeinsConfigFile SpiritVeins { get; private set; } = new();
    public CaveGardenConfigFile CaveGarden { get; private set; } = new();
    public SpecializationConfigFile Specialization { get; private set; } = new();
    public ConstitutionConfigFile Constitution { get; private set; } = new();
    public SpiritRootsConfigFile SpiritRoots { get; private set; } = new();
    public DaoFruitsConfigFile DaoFruits { get; private set; } = new();
    public MentorshipConfigFile Mentorship { get; private set; } = new();
    public EquipmentRefineConfigFile EquipmentRefine { get; private set; } = new();
    public CooldownsConfigFile Cooldowns { get; private set; } = new();
    public NobilityConfigFile Nobility { get; private set; } = new();
    public ParadiseConfigFile Paradise { get; private set; } = new();
    public EndgameConfigFile Endgame { get; private set; } = new();
    public ShopConfigFile Shop { get; private set; } = new();
    public CharmConfigFile Charm { get; private set; } = new();
    public XianNuConfigFile XianNu { get; private set; } = new();
    public GuildWarConfigFile GuildWar { get; private set; } = new();
    public HardMapsConfigFile HardMaps { get; private set; } = new();
    public EquipmentSetsConfigFile EquipmentSets { get; private set; } = new();
    public DivineWeaponsConfigFile DivineWeapons { get; private set; } = new();
    public ZodiacConfigFile Zodiac { get; private set; } = new();
    public EconomyConfigFile Economy { get; private set; } = new();
    public HeavenlyCourtConfigFile HeavenlyCourt { get; private set; } = new();
    public TradeMarketConfigFile TradeMarket { get; private set; } = new();
    public CommandsConfigFile Commands { get; private set; } = new();
    public ActivityScheduleConfigFile ActivitySchedule { get; private set; } = new();
    public TextTemplatesConfigFile TextTemplates { get; private set; } = new();
    public RealmLevelsConfigFile RealmLevels { get; private set; } = new();
    public RealmExpCurveConfigFile RealmExpCurve { get; private set; } = new();
    public RealmAscensionRequirementsConfigFile RealmAscension { get; private set; } = new();
    public TianjiShopConfigFile TianjiShop { get; private set; } = new();
    public EquipmentRealmsConfigFile EquipmentRealms { get; private set; } = new();
    public EquipmentGradeRatesConfigFile EquipmentGradeRates { get; private set; } = new();
    public EquipmentForgeRulesConfigFile EquipmentForge { get; private set; } = new();
    public EquipmentStatCapsConfigFile EquipmentStatCaps { get; private set; } = new();
    public EquipmentPowerFormulaConfigFile EquipmentPowerFormula { get; private set; } = new();
    public EquipmentNamePoolsConfigFile EquipmentNamePools { get; private set; } = new();
    public EquipmentNamePoolsByLevelConfigFile EquipmentNamePoolsByLevel { get; private set; } = new();
    public LevelGrowthRulesConfigFile LevelGrowthRules { get; private set; } = new();
    public KunlunTrialRanksConfigFile KunlunTrialRanks { get; private set; } = new();
    public KunlunTrialRulesConfigFile KunlunTrialRules { get; private set; } = new();
    public ConquestTokenRulesConfigFile ConquestTokenRules { get; private set; } = new();
    public ConquestSweepRewardsConfigFile ConquestSweepRewards { get; private set; } = new();
    public ConquestTokenLevelingConfigFile ConquestTokenLeveling { get; private set; } = new();
    public ConquestBeastRulesConfigFile ConquestBeastRules { get; private set; } = new();
    public ConquestBeastParticipationRulesConfigFile ConquestBeastParticipation { get; private set; } = new();
    public ConquestTokenRewardBonusConfigFile ConquestTokenRewardBonus { get; private set; } = new();
    public ConquestAncestorSetRulesConfigFile ConquestAncestorSetRules { get; private set; } = new();
    public SpiritualRootsGameplayConfigFile SpiritualRootsGameplay { get; private set; } = new();
    public SpiritualRootSkillsConfigFile SpiritualRootSkills { get; private set; } = new();
    public SpiritualRootRestraintsConfigFile SpiritualRootRestraints { get; private set; } = new();
    public SpiritualSkillProgressionConfigFile SpiritualSkillProgression { get; private set; } = new();
    public SpiritualSkillCostsConfigFile SpiritualSkillCosts { get; private set; } = new();
    public ArtifactSetEffectsConfigFile ArtifactSetEffects { get; private set; } = new();
    public DomainDefinitionsConfigFile DomainDefinitions { get; private set; } = new();
    public DomainRestrictionsConfigFile DomainRestrictions { get; private set; } = new();
    public DomainHeartMethodRequirementsConfigFile DomainHeartMethodRequirements { get; private set; } = new();
    public DomainUpgradeProgressionConfigFile DomainUpgradeProgression { get; private set; } = new();
    public DaoFruitPoolsConfigFile DaoFruitPools { get; private set; } = new();
    public TimeSpacePowersConfigFile TimeSpacePowers { get; private set; } = new();
    public ResourceEnergyRulesConfigFile ResourceEnergyRules { get; private set; } = new();
    public DomainEffectsConfigFile DomainEffects { get; private set; } = new();
    public KunlunHeartMethodExtendedConfigFile KunlunHeartMethodExtended { get; private set; } = new();
    public EquipmentWashRulesConfigFile EquipmentWashRules { get; private set; } = new();
    public EquipmentRefineRulesConfigFile EquipmentRefineRules { get; private set; } = new();
    public EquipmentEnchantRulesConfigFile EquipmentEnchantRules { get; private set; } = new();
    public EquipmentTransferRulesConfigFile EquipmentTransferRules { get; private set; } = new();
    public ArtifactForgeRulesConfigFile ArtifactForgeRules { get; private set; } = new();
    public ArtifactGrowthRulesConfigFile ArtifactGrowthRules { get; private set; } = new();
    public EquipmentSetReforgeRulesConfigFile EquipmentSetReforgeRules { get; private set; } = new();
    public KunlunCultivationRoomConfigFile KunlunCultivationRoom { get; private set; } = new();

    public bool IsKunlunCultivationRoomActive =>
        string.Equals(KunlunCultivationRoom.Status, "active", StringComparison.OrdinalIgnoreCase);

    public bool IsArtifactForgeActive =>
        string.Equals(ArtifactForgeRules.Status, "active", StringComparison.OrdinalIgnoreCase);

    public bool IsArtifactGrowthActive =>
        string.Equals(ArtifactGrowthRules.Status, "active", StringComparison.OrdinalIgnoreCase);

    public bool IsEquipmentSetReforgeActive =>
        string.Equals(EquipmentSetReforgeRules.Status, "active", StringComparison.OrdinalIgnoreCase);

    public bool IsEquipmentWashActive =>
        string.Equals(EquipmentWashRules.Status, "active", StringComparison.OrdinalIgnoreCase);

    public bool IsEquipmentRefineRulesActive =>
        string.Equals(EquipmentRefineRules.Status, "active", StringComparison.OrdinalIgnoreCase);

    public bool IsEquipmentEnchantActive =>
        string.Equals(EquipmentEnchantRules.Status, "active", StringComparison.OrdinalIgnoreCase);

    public bool IsEquipmentTransferActive =>
        string.Equals(EquipmentTransferRules.Status, "active", StringComparison.OrdinalIgnoreCase);

    public bool IsDomainGameplayActive =>
        string.Equals(DomainDefinitions.Status, "active", StringComparison.OrdinalIgnoreCase)
        && string.Equals(DomainUpgradeProgression.Status, "active", StringComparison.OrdinalIgnoreCase);

    public bool IsDaoFruitPoolsActive =>
        string.Equals(DaoFruitPools.Status, "active", StringComparison.OrdinalIgnoreCase)
        && DaoFruitPools.Drops.Count > 0;

    public bool IsTimeSpacePowersActive =>
        string.Equals(TimeSpacePowers.Status, "active", StringComparison.OrdinalIgnoreCase);

    public bool IsResourceEnergyActive =>
        string.Equals(ResourceEnergyRules.Status, "active", StringComparison.OrdinalIgnoreCase);

    public bool IsKunlunHeartMethodActive =>
        string.Equals(KunlunHeartMethodExtended.Status, "active", StringComparison.OrdinalIgnoreCase);

    public bool IsSpiritualRootGameplayActive =>
        string.Equals(SpiritualRootsGameplay.Status, "active", StringComparison.OrdinalIgnoreCase)
        && string.Equals(SpiritualRootSkills.Status, "active", StringComparison.OrdinalIgnoreCase)
        && string.Equals(SpiritualRootRestraints.Status, "active", StringComparison.OrdinalIgnoreCase)
        && string.Equals(SpiritualSkillProgression.Status, "active", StringComparison.OrdinalIgnoreCase)
        && string.Equals(SpiritualSkillCosts.Status, "active", StringComparison.OrdinalIgnoreCase);

    public bool IsConquestTokenActive =>
        string.Equals(ConquestTokenRules.Status, "active", StringComparison.OrdinalIgnoreCase)
        && string.Equals(ConquestSweepRewards.Status, "active", StringComparison.OrdinalIgnoreCase);

    public bool IsConquestTokenLevelingActive =>
        string.Equals(ConquestTokenLeveling.Status, "active", StringComparison.OrdinalIgnoreCase)
        && ConquestTokenLeveling.Segments.Count > 0;

    public bool IsConquestBeastActive =>
        IsConquestTokenActive
        && string.Equals(ConquestBeastRules.Status, "active", StringComparison.OrdinalIgnoreCase)
        && ConquestBeastRules.Pools.Count > 0;

    public bool IsConquestAncestorSetActive =>
        IsConquestBeastActive
        && string.Equals(ConquestAncestorSetRules.Status, "active", StringComparison.OrdinalIgnoreCase)
        && string.Equals(ConquestAncestorSetRules.Source, "conquest_beast", StringComparison.OrdinalIgnoreCase)
        && ConquestAncestorSetRules.Set.Parts.Count >= 6;

    public bool IsKunlunTrialActive =>
        string.Equals(KunlunTrialRanks.Status, "active", StringComparison.OrdinalIgnoreCase)
        && string.Equals(KunlunTrialRules.Status, "active", StringComparison.OrdinalIgnoreCase);

    public bool IsRealmAscensionActive =>
        string.Equals(RealmAscension.Status, "active", StringComparison.OrdinalIgnoreCase);

    public bool IsNormalEquipmentActive =>
        string.Equals(EquipmentRealms.Status, "active", StringComparison.OrdinalIgnoreCase)
        && string.Equals(EquipmentForge.Status, "active", StringComparison.OrdinalIgnoreCase);

    public bool IsTianjiShopActive =>
        string.Equals(TianjiShop.Status, "active", StringComparison.OrdinalIgnoreCase);

    public bool IsRunRingBoxesActive =>
        string.Equals(RunRingBoxes.Status, "active", StringComparison.OrdinalIgnoreCase);

    public bool IsRunRingTaskQuotasActive =>
        string.Equals(RunRingTaskQuotas.Status, "active", StringComparison.OrdinalIgnoreCase);

    public GameConfigStore(DataPaths paths, ILogger<GameConfigStore> logger)
    {
        _paths = paths;
        _logger = logger;
    }

    public async Task ReloadAsync(CancellationToken cancellationToken = default) =>
        await LoadAsync(cancellationToken);

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            Realms = await LoadRequiredAsync<RealmsConfigFile>("realms.json", cancellationToken);
            Maps = await LoadRequiredAsync<MapsConfigFile>("maps.json", cancellationToken);
            ExpLevels = await LoadRequiredAsync<ExpLevelsConfigFile>("exp_levels.json", cancellationToken);
            LifeSkills = await LoadRequiredAsync<LifeSkillsConfigFile>("life_skills.json", cancellationToken);
            Mining = await LoadRequiredAsync<GatheringAreasFile>("mining_areas.json", cancellationToken);
            Herbs = await LoadRequiredAsync<GatheringAreasFile>("herb_areas.json", cancellationToken);
            Items = await LoadRequiredAsync<ItemsConfigFile>("items.json", cancellationToken);
            Alchemy = await LoadRequiredAsync<AlchemyRecipesFile>("alchemy_recipes.json", cancellationToken);
            Forge = await LoadRequiredAsync<ForgeRecipesFile>("forge_recipes.json", cancellationToken);
            ForgeTiers = await LoadRequiredAsync<ForgeTiersConfigFile>("forge_tiers.json", cancellationToken);
            OreShop = await LoadRequiredAsync<OreShopConfigFile>("ore_shop.json", cancellationToken);
            WorldBoss = await LoadRequiredAsync<WorldBossConfigFile>("world_boss.json", cancellationToken);
            Dungeons = await LoadRequiredAsync<DungeonsConfigFile>("dungeons.json", cancellationToken);
            RunRing = await LoadRequiredAsync<RunRingConfigFile>("run_ring.json", cancellationToken);
            RunRingBoxes = await LoadActiveRequiredAsync<RunRingBoxesConfigFile>("run_ring_boxes.json", cancellationToken);
            RunRingTaskQuotas = await LoadActiveRequiredAsync<RunRingTaskQuotasConfigFile>("run_ring_task_quotas.json", cancellationToken);
            NascentSoul = await LoadRequiredAsync<NascentSoulConfigFile>("nascent_soul.json", cancellationToken);
            NascentExplore = await LoadRequiredAsync<NascentExploreConfigFile>("nascent_explore.json", cancellationToken);
            XianYuan = await LoadRequiredAsync<XianYuanConfigFile>("xianyuan.json", cancellationToken);
            Guild = await LoadRequiredAsync<GuildConfigFile>("guild.json", cancellationToken);
            DailyTasks = await LoadRequiredAsync<DailyTasksConfigFile>("daily_tasks.json", cancellationToken);
            Lundao = await LoadRequiredAsync<LundaoConfigFile>("lundao.json", cancellationToken);
            ZhenwoTower = await LoadRequiredAsync<ZhenwoTowerConfigFile>("zhenwo_tower.json", cancellationToken);
            Treasures = await LoadRequiredAsync<TreasuresConfigFile>("treasures.json", cancellationToken);
            Kunlun = await LoadRequiredAsync<KunlunConfigFile>("kunlun.json", cancellationToken);
            KunlunDonation = await LoadActiveRequiredAsync<KunlunDonationItemsConfigFile>("kunlun_donation_items.json", cancellationToken);
            KunlunExchangeShop = await LoadActiveRequiredAsync<KunlunExchangeShopConfigFile>("kunlun_exchange_shop.json", cancellationToken);
            KunlunReputationRewards = await LoadActiveRequiredAsync<KunlunReputationRewardsConfigFile>("kunlun_reputation_rewards.json", cancellationToken);
            BattlefieldRanks = await LoadActiveRequiredAsync<BattlefieldRanksConfigFile>("battlefield_ranks.json", cancellationToken);
            BattlefieldRewards = await LoadActiveRequiredAsync<BattlefieldRewardsConfigFile>("battlefield_rewards.json", cancellationToken);
            BattlefieldShop = await LoadActiveRequiredAsync<BattlefieldShopConfigFile>("battlefield_shop.json", cancellationToken);
            BattlefieldRandomPools = await LoadActiveRequiredAsync<BattlefieldRandomPoolsConfigFile>("battlefield_random_pools.json", cancellationToken);
            BattlefieldRules = await LoadActiveRequiredAsync<BattlefieldRulesConfigFile>("battlefield_rules.json", cancellationToken);
            Codex = await LoadRequiredAsync<CodexConfigFile>("codex.json", cancellationToken);
            Pets = await LoadRequiredAsync<PetsConfigFile>("pets.json", cancellationToken);
            Fishing = await LoadRequiredAsync<FishingConfigFile>("fishing.json", cancellationToken);
            Expedition = await LoadRequiredAsync<ExpeditionConfigFile>("expedition.json", cancellationToken);
            Arena = await LoadRequiredAsync<ArenaConfigFile>("arena.json", cancellationToken);
            Partner = await LoadRequiredAsync<PartnerConfigFile>("partner.json", cancellationToken);
            HardDungeons = await LoadRequiredAsync<HardDungeonsConfigFile>("hard_dungeons.json", cancellationToken);
            ExpeditionDungeons = await LoadRequiredAsync<ExpeditionDungeonsConfigFile>("expedition_dungeons.json", cancellationToken);
            Rank3v3 = await LoadRequiredAsync<Rank3v3ConfigFile>("rank_3v3.json", cancellationToken);
            HeartMethods = await LoadRequiredAsync<HeartMethodsConfigFile>("heart_methods.json", cancellationToken);
            Cave = await LoadRequiredAsync<CaveConfigFile>("cave_config.json", cancellationToken);
            SpiritVeins = await LoadRequiredAsync<SpiritVeinsConfigFile>("spirit_veins.json", cancellationToken);
            CaveGarden = await LoadRequiredAsync<CaveGardenConfigFile>("cave_garden.json", cancellationToken);
            Specialization = await LoadRequiredAsync<SpecializationConfigFile>("specialization.json", cancellationToken);
            Constitution = await LoadRequiredAsync<ConstitutionConfigFile>("constitution.json", cancellationToken);
            SpiritRoots = await LoadRequiredAsync<SpiritRootsConfigFile>("spirit_roots.json", cancellationToken);
            DaoFruits = await LoadRequiredAsync<DaoFruitsConfigFile>("dao_fruits.json", cancellationToken);
            Mentorship = await LoadRequiredAsync<MentorshipConfigFile>("mentorship.json", cancellationToken);
            EquipmentRefine = await LoadRequiredAsync<EquipmentRefineConfigFile>("equipment_refine.json", cancellationToken);
            Cooldowns = await LoadRequiredAsync<CooldownsConfigFile>("cooldowns.json", cancellationToken);
            Nobility = await LoadRequiredAsync<NobilityConfigFile>("nobility.json", cancellationToken);
            Paradise = await LoadRequiredAsync<ParadiseConfigFile>("paradise.json", cancellationToken);
            Endgame = await LoadRequiredAsync<EndgameConfigFile>("endgame.json", cancellationToken);
            Shop = await LoadRequiredAsync<ShopConfigFile>("shop.json", cancellationToken);
            Charm = await LoadRequiredAsync<CharmConfigFile>("charm.json", cancellationToken);
            XianNu = await LoadRequiredAsync<XianNuConfigFile>("xiannu.json", cancellationToken);
            GuildWar = await LoadRequiredAsync<GuildWarConfigFile>("guild_war.json", cancellationToken);
            HardMaps = await LoadRequiredAsync<HardMapsConfigFile>("hard_maps.json", cancellationToken);
            EquipmentSets = await LoadRequiredAsync<EquipmentSetsConfigFile>("equipment_sets.json", cancellationToken);
            DivineWeapons = await LoadRequiredAsync<DivineWeaponsConfigFile>("divine_weapons.json", cancellationToken);
            Zodiac = await LoadRequiredAsync<ZodiacConfigFile>("zodiac.json", cancellationToken);
            Economy = await LoadRequiredAsync<EconomyConfigFile>("economy.json", cancellationToken);
            HeavenlyCourt = await LoadRequiredAsync<HeavenlyCourtConfigFile>("heavenly_court.json", cancellationToken);
            TradeMarket = await LoadRequiredAsync<TradeMarketConfigFile>("trade_market.json", cancellationToken);
            Commands = await LoadRequiredAsync<CommandsConfigFile>("commands.json", cancellationToken);
            ActivitySchedule = await LoadRequiredAsync<ActivityScheduleConfigFile>("activity_schedule.json", cancellationToken);
            TextTemplates = await LoadRequiredAsync<TextTemplatesConfigFile>("text_templates.json", cancellationToken);
            RealmLevels = await LoadActiveOptionalAsync<RealmLevelsConfigFile>("realm_levels.json", cancellationToken)
                          ?? new RealmLevelsConfigFile();
            RealmExpCurve = await LoadActiveOptionalAsync<RealmExpCurveConfigFile>("realm_exp_curve.json", cancellationToken)
                            ?? new RealmExpCurveConfigFile();
            RealmAscension = await LoadActiveOptionalAsync<RealmAscensionRequirementsConfigFile>(
                "realm_ascension_requirements.json", cancellationToken) ?? new RealmAscensionRequirementsConfigFile();
            TianjiShop = await LoadActiveOptionalAsync<TianjiShopConfigFile>("tianji_shop.json", cancellationToken)
                           ?? new TianjiShopConfigFile();
            EquipmentRealms = await LoadActiveOptionalAsync<EquipmentRealmsConfigFile>("equipment_realms.json", cancellationToken)
                              ?? new EquipmentRealmsConfigFile();
            EquipmentGradeRates = await LoadActiveOptionalAsync<EquipmentGradeRatesConfigFile>("equipment_grade_rates.json", cancellationToken)
                                  ?? new EquipmentGradeRatesConfigFile();
            EquipmentForge = await LoadActiveOptionalAsync<EquipmentForgeRulesConfigFile>("equipment_forge_rules.json", cancellationToken)
                             ?? new EquipmentForgeRulesConfigFile();
            EquipmentStatCaps = await LoadActiveOptionalAsync<EquipmentStatCapsConfigFile>("equipment_stat_caps.json", cancellationToken)
                                ?? new EquipmentStatCapsConfigFile();
            EquipmentPowerFormula = await LoadActiveOptionalAsync<EquipmentPowerFormulaConfigFile>("equipment_power_formula.json", cancellationToken)
                                    ?? new EquipmentPowerFormulaConfigFile();
            EquipmentNamePools = await LoadActiveOptionalAsync<EquipmentNamePoolsConfigFile>("equipment_name_pools.json", cancellationToken)
                                 ?? new EquipmentNamePoolsConfigFile();
            EquipmentNamePoolsByLevel = await LoadActiveOptionalAsync<EquipmentNamePoolsByLevelConfigFile>(
                                          "equipment_name_pools_by_level.json", cancellationToken)
                                      ?? new EquipmentNamePoolsByLevelConfigFile();
            LevelGrowthRules = await LoadActiveOptionalAsync<LevelGrowthRulesConfigFile>(
                                   "level_growth_rules.json", cancellationToken)
                               ?? new LevelGrowthRulesConfigFile();
            KunlunTrialRanks = await LoadActiveOptionalAsync<KunlunTrialRanksConfigFile>(
                                   "kunlun_trial_ranks.json", cancellationToken)
                               ?? new KunlunTrialRanksConfigFile();
            KunlunTrialRules = await LoadActiveOptionalAsync<KunlunTrialRulesConfigFile>(
                                   "kunlun_trial_rules.json", cancellationToken)
                               ?? new KunlunTrialRulesConfigFile();
            ConquestTokenRules = await LoadActiveOptionalAsync<ConquestTokenRulesConfigFile>(
                                     "conquest_token_rules.json", cancellationToken)
                                 ?? new ConquestTokenRulesConfigFile();
            ConquestSweepRewards = await LoadActiveOptionalAsync<ConquestSweepRewardsConfigFile>(
                                       "conquest_sweep_rewards.json", cancellationToken)
                                   ?? new ConquestSweepRewardsConfigFile();
            ConquestTokenLeveling = await LoadActiveOptionalAsync<ConquestTokenLevelingConfigFile>(
                                          "conquest_token_leveling.json", cancellationToken)
                                      ?? new ConquestTokenLevelingConfigFile();
            ConquestBeastRules = await LoadActiveOptionalAsync<ConquestBeastRulesConfigFile>(
                                       "conquest_beast_rules.json", cancellationToken)
                                   ?? new ConquestBeastRulesConfigFile();
            ConquestBeastParticipation = await LoadActiveOptionalAsync<ConquestBeastParticipationRulesConfigFile>(
                                               "conquest_beast_participation_rules.json", cancellationToken)
                                           ?? new ConquestBeastParticipationRulesConfigFile();
            ConquestTokenRewardBonus = await LoadActiveOptionalAsync<ConquestTokenRewardBonusConfigFile>(
                                           "conquest_token_reward_bonus.json", cancellationToken)
                                       ?? new ConquestTokenRewardBonusConfigFile();
            ConquestAncestorSetRules = await LoadActiveOptionalAsync<ConquestAncestorSetRulesConfigFile>(
                                             "conquest_ancestor_set_rules.json", cancellationToken)
                                         ?? new ConquestAncestorSetRulesConfigFile();
            SpiritualRootsGameplay = await LoadActiveRequiredAsync<SpiritualRootsGameplayConfigFile>(
                                         "spiritual_roots.json", cancellationToken);
            SpiritualRootSkills = await LoadActiveRequiredAsync<SpiritualRootSkillsConfigFile>(
                                      "spiritual_root_skills.json", cancellationToken);
            SpiritualRootRestraints = await LoadActiveRequiredAsync<SpiritualRootRestraintsConfigFile>(
                                          "spiritual_root_restraints.json", cancellationToken);
            SpiritualSkillProgression = await LoadActiveRequiredAsync<SpiritualSkillProgressionConfigFile>(
                                            "spiritual_skill_progression.json", cancellationToken);
            SpiritualSkillCosts = await LoadActiveRequiredAsync<SpiritualSkillCostsConfigFile>(
                                      "spiritual_skill_costs.json", cancellationToken);
            ArtifactSetEffects = await LoadActiveOptionalAsync<ArtifactSetEffectsConfigFile>(
                                       "artifact_set_effects.json", cancellationToken)
                                   ?? new ArtifactSetEffectsConfigFile();
            DomainDefinitions = await LoadActiveOptionalAsync<DomainDefinitionsConfigFile>(
                                      "domain_definitions.json", cancellationToken)
                                  ?? new DomainDefinitionsConfigFile();
            DomainRestrictions = await LoadActiveOptionalAsync<DomainRestrictionsConfigFile>(
                                       "domain_restrictions.json", cancellationToken)
                                   ?? new DomainRestrictionsConfigFile();
            DomainHeartMethodRequirements = await LoadActiveOptionalAsync<DomainHeartMethodRequirementsConfigFile>(
                                                    "domain_heart_method_requirements.json", cancellationToken)
                                                ?? new DomainHeartMethodRequirementsConfigFile();
            DomainUpgradeProgression = await LoadActiveOptionalAsync<DomainUpgradeProgressionConfigFile>(
                                             "domain_upgrade_progression.json", cancellationToken)
                                         ?? new DomainUpgradeProgressionConfigFile();
            DaoFruitPools = await LoadActiveOptionalAsync<DaoFruitPoolsConfigFile>(
                                  "dao_fruit_pools.json", cancellationToken)
                              ?? new DaoFruitPoolsConfigFile();
            TimeSpacePowers = await LoadActiveOptionalAsync<TimeSpacePowersConfigFile>(
                                  "time_space_powers.json", cancellationToken)
                              ?? new TimeSpacePowersConfigFile();
            ResourceEnergyRules = await LoadActiveOptionalAsync<ResourceEnergyRulesConfigFile>(
                                        "resource_energy_rules.json", cancellationToken)
                                    ?? new ResourceEnergyRulesConfigFile();
            DomainEffects = await LoadActiveOptionalAsync<DomainEffectsConfigFile>(
                                  "domain_effects.json", cancellationToken)
                              ?? new DomainEffectsConfigFile();
            KunlunHeartMethodExtended = await LoadActiveOptionalAsync<KunlunHeartMethodExtendedConfigFile>(
                                          "kunlun_heart_method_extended.json", cancellationToken)
                                      ?? new KunlunHeartMethodExtendedConfigFile();
            EquipmentWashRules = await LoadActiveOptionalAsync<EquipmentWashRulesConfigFile>(
                                       "equipment_wash_rules.json", cancellationToken)
                                   ?? new EquipmentWashRulesConfigFile();
            EquipmentRefineRules = await LoadActiveOptionalAsync<EquipmentRefineRulesConfigFile>(
                                       "equipment_refine_rules.json", cancellationToken)
                                   ?? new EquipmentRefineRulesConfigFile();
            EquipmentEnchantRules = await LoadActiveOptionalAsync<EquipmentEnchantRulesConfigFile>(
                                        "equipment_enchant_rules.json", cancellationToken)
                                    ?? new EquipmentEnchantRulesConfigFile();
            EquipmentTransferRules = await LoadActiveOptionalAsync<EquipmentTransferRulesConfigFile>(
                                         "equipment_transfer_rules.json", cancellationToken)
                                     ?? new EquipmentTransferRulesConfigFile();
            ArtifactForgeRules = await LoadActiveOptionalAsync<ArtifactForgeRulesConfigFile>(
                                     "artifact_forge_rules.json", cancellationToken)
                                 ?? new ArtifactForgeRulesConfigFile();
            ArtifactGrowthRules = await LoadActiveOptionalAsync<ArtifactGrowthRulesConfigFile>(
                                      "artifact_growth_rules.json", cancellationToken)
                                  ?? new ArtifactGrowthRulesConfigFile();
            EquipmentSetReforgeRules = await LoadActiveOptionalAsync<EquipmentSetReforgeRulesConfigFile>(
                                           "equipment_set_reforge_rules.json", cancellationToken)
                                       ?? new EquipmentSetReforgeRulesConfigFile();
            KunlunCultivationRoom = await LoadActiveOptionalAsync<KunlunCultivationRoomConfigFile>(
                                        "kunlun_cultivation_room.json", cancellationToken)
                                    ?? new KunlunCultivationRoomConfigFile();
            if (string.Equals(RealmExpCurve.Status, "active", StringComparison.OrdinalIgnoreCase))
                RealmExpCurveBootstrap.EnsureAnchors(RealmExpCurve);
            _logger.LogInformation("玩法配置已全部加载（{Count} 个 JSON）", 80);
        }
        catch (GameConfigLoadException ex)
        {
            _logger.LogError(ex, "玩法配置加载失败，服务将拒绝启动：{File}", ex.FileName);
            throw;
        }
    }

    public ItemDef? GetItem(string key) => Items.Items.FirstOrDefault(i => i.Key == key);

    public string GetItemName(string key) => GetItem(key)?.Name ?? key;

    public string GetRealmName(int level)
    {
        foreach (var r in Realms.Realms)
        {
            if (level >= r.MinLevel && level <= r.MaxLevel)
                return r.Name;
        }
        return "凡人";
    }

    public long GetExpToNext(int level)
    {
        if (string.Equals(RealmExpCurve.Status, "active", StringComparison.OrdinalIgnoreCase) &&
            RealmExpCurve.Anchors.Count > 0)
            return InterpolateExp(RealmExpCurve.Anchors, level);

        var anchors = ExpLevels.Anchors.OrderBy(a => a.Level).ToList();
        if (anchors.Count == 0) return 1000L * level;

        return InterpolateExp(anchors, level);
    }

    private static long InterpolateExp(List<ExpAnchor> anchors, int level)
    {
        anchors = anchors.OrderBy(a => a.Level).ToList();
        if (anchors.Count == 0) return 1000L * level;
        if (level <= anchors[0].Level) return anchors[0].ExpToNext;
        if (level >= anchors[^1].Level) return anchors[^1].ExpToNext;

        for (var i = 0; i < anchors.Count - 1; i++)
        {
            var a = anchors[i];
            var b = anchors[i + 1];
            if (level >= a.Level && level < b.Level)
            {
                var t = (double)(level - a.Level) / (b.Level - a.Level);
                return (long)(a.ExpToNext + t * (b.ExpToNext - a.ExpToNext));
            }
        }

        return anchors[^1].ExpToNext;
    }

    private async Task<T> LoadActiveRequiredAsync<T>(string fileName, CancellationToken cancellationToken) where T : class
    {
        var path = Path.Combine(_paths.GameConfigDir, fileName);
        if (!File.Exists(path))
            throw new GameConfigLoadException(fileName, $"必需玩法配置缺失: {fileName}，路径: {path}");

        var text = await File.ReadAllTextAsync(path, cancellationToken);
        try
        {
            using var doc = JsonDocument.Parse(text);
            if (doc.RootElement.TryGetProperty("status", out var st) &&
                string.Equals(st.GetString(), "draft", StringComparison.OrdinalIgnoreCase))
            {
                throw new GameConfigLoadException(
                    fileName,
                    $"{fileName} 为 draft，运行时仅加载 status=active 的配置");
            }

            var model = JsonSerializer.Deserialize<T>(text, _json);
            if (model is null)
                throw new GameConfigLoadException(fileName, $"玩法配置反序列化为 null: {fileName}");
            return model;
        }
        catch (JsonException ex)
        {
            throw new GameConfigLoadException(fileName, $"玩法配置 JSON 格式损坏: {fileName} — {ex.Message}", ex);
        }
    }

    private async Task<T?> LoadActiveOptionalAsync<T>(string fileName, CancellationToken cancellationToken) where T : class
    {
        var path = Path.Combine(_paths.GameConfigDir, fileName);
        if (!File.Exists(path)) return null;
        var text = await File.ReadAllTextAsync(path, cancellationToken);
        try
        {
            using var doc = JsonDocument.Parse(text);
            if (doc.RootElement.TryGetProperty("status", out var st) &&
                string.Equals(st.GetString(), "draft", StringComparison.OrdinalIgnoreCase))
                return null;
            return JsonSerializer.Deserialize<T>(text, _json);
        }
        catch (JsonException ex)
        {
            throw new GameConfigLoadException(fileName, $"玩法配置 JSON 格式损坏: {fileName} — {ex.Message}", ex);
        }
    }

    private async Task<T> LoadRequiredAsync<T>(string fileName, CancellationToken cancellationToken) where T : class
    {
        var path = Path.Combine(_paths.GameConfigDir, fileName);
        if (!File.Exists(path))
        {
            throw new GameConfigLoadException(
                fileName,
                $"必需玩法配置缺失: {fileName}，路径: {path}");
        }

        try
        {
            await using var fs = File.OpenRead(path);
            var model = await JsonSerializer.DeserializeAsync<T>(fs, _json, cancellationToken);
            if (model is null)
            {
                throw new GameConfigLoadException(
                    fileName,
                    $"玩法配置反序列化为 null: {fileName}，路径: {path}");
            }

            return model;
        }
        catch (JsonException ex)
        {
            throw new GameConfigLoadException(
                fileName,
                $"玩法配置 JSON 格式损坏: {fileName}，路径: {path} — {ex.Message}",
                ex);
        }
    }
}
