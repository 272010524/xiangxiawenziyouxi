using Microsoft.Extensions.DependencyInjection;
using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Commands.Handlers;

namespace Xiuxian.Game.Commands.Modules;

public static class CommandRegistrationModules
{
    public static void RegisterAllModules(IServiceCollection services)
    {
        RegisterCoreModule(services);
        RegisterGrowthAndDungeonModule(services);
        RegisterSocialModule(services);
        RegisterCombatAndEventModule(services);
        RegisterAdminAndMarketModule(services);
    }

    private static void RegisterCoreModule(IServiceCollection services)
    {
        Register<PingCommandHandler>(services);
        Register<HelpCommandHandler>(services);
        Register<PlayGuideCommandHandler>(services);
        Register<AnnouncementCommandHandler>(services);
        Register<RegisterCommandHandler>(services);
        Register<AttributeCommandHandler>(services);
        Register<LevelUpCommandHandler>(services);
        Register<RealmCommandHandler>(services);
        Register<AncestorRealmCommandHandler>(services);
        Register<BackpackCommandHandler>(services);
        Register<MapCommandHandler>(services);
        Register<MoveMapCommandHandler>(services);
        Register<LianliCommandHandler>(services);
        Register<EndLianliCommandHandler>(services);
        Register<MoveCaveCommandHandler>(services);
        Register<DazuoCommandHandler>(services);
        Register<EndDazuoCommandHandler>(services);
        Register<StatusCommandHandler>(services);
        Register<CaveCommandHandler>(services);
    }

    private static void RegisterGrowthAndDungeonModule(IServiceCollection services)
    {
        Register<LifeSkillsCommandHandler>(services); Register<MiningAreasCommandHandler>(services); Register<HerbAreasCommandHandler>(services); Register<MoveMineCommandHandler>(services); Register<MoveHerbCommandHandler>(services); Register<MineAfkCommandHandler>(services); Register<EndMineCommandHandler>(services); Register<HerbAfkCommandHandler>(services); Register<EndHerbCommandHandler>(services); Register<AlchemyBagCommandHandler>(services); Register<ForgeBagCommandHandler>(services); Register<AlchemyCommandHandler>(services); Register<BatchAlchemyCommandHandler>(services); Register<ForgeCommandHandler>(services); Register<UsePillCommandHandler>(services); Register<DungeonListHandler>(services); Register<EnterDungeonHandler>(services); Register<StartDungeonChallengeHandler>(services); Register<SweepDungeonHandler>(services); Register<ClaimDungeonHandler>(services); Register<RunRingHandler>(services); Register<RunRingRaidHandler>(services); Register<SubmitEquipmentRunRingHandler>(services); Register<SubmitRunRingHandler>(services); Register<RunRingResetHandler>(services); Register<GmRunRingClearHandler>(services); Register<RunRingBoxHomeHandler>(services); Register<OpenQiankunBoxHandler>(services); Register<OpenHongmengBoxHandler>(services); Register<UseHongmengXianqiHandler>(services); Register<DisturbPlayerHandler>(services); Register<PotentialCommandHandler>(services); Register<PotentialHelpCommandHandler>(services); Register<PotentialRespecCommandHandler>(services); Register<AllocateConstitutionHandler>(services); Register<AllocateStrengthHandler>(services); Register<AllocateEnduranceHandler>(services); Register<AllocateAgilityHandler>(services); Register<NascentSoulCommandHandler>(services); Register<NascentLevelUpHandler>(services); Register<NascentRefineHandler>(services);
        Register<NascentRealmCommandHandler>(services); Register<NascentRerefineHandler>(services); Register<NascentDinglingRerefineHandler>(services);
        Register<ExploreCommandHandler>(services); Register<BatchExploreHandler>(services); Register<ExploreChoice1Handler>(services); Register<ExploreChoice2Handler>(services); Register<ExploreChoice3Handler>(services);
        Register<RelicListHandler>(services); Register<RelicSignupHandler>(services); Register<RelicClaimHandler>(services);
        Register<XianYuanCommandHandler>(services); Register<IdentifyXianYuanCountHandler>(services); Register<IdentifyXianYuanBatchHandler>(services); Register<QueryRedNameHandler>(services); Register<MyRedNameHandler>(services); Register<UsePardonHandler>(services); Register<DailyCommandHandler>(services); Register<DailyReminderHandler>(services); Register<ClaimDailyHandler>(services); Register<SignInCommandHandler>(services); Register<LundaoCommandHandler>(services); Register<RematchLundaoHandler>(services); Register<TowerCommandHandler>(services); Register<ChallengeTowerHandler>(services); Register<SweepTowerHandler>(services); Register<ViewTowerBossHandler>(services); Register<FastChallengeTowerHandler>(services); Register<TowerReplayHandler>(services); Register<TreasureCommandHandler>(services); Register<TreasureBagHandler>(services); Register<EquipTreasureHandler>(services); Register<UpgradeTreasureHandler>(services); Register<BenmingTreasureHandler>(services); Register<TreasureIntroHandler>(services); Register<KunlunCommandHandler>(services); Register<KunlunCultivationMenuHandler>(services);
        Register<EnterKunlunRoomHandler>(services); Register<EndKunlunCultivateHandler>(services);
        Register<InviteDualCultivateHandler>(services); Register<AcceptDualCultivateHandler>(services);
        Register<EndDualCultivateHandler>(services); Register<ClaimDualCultivateHandler>(services);
        Register<KunlunDonateHandler>(services); Register<KunlunExchangeHandler>(services); Register<KunlunCultivateHandler>(services);
        Register<KunlunDonateMenuHandler>(services); Register<KunlunEquipmentPageHandler>(services); Register<KunlunHerbPageHandler>(services); Register<KunlunOrePageHandler>(services); Register<KunlunPillPageHandler>(services);
        Register<DonateEquipmentHandler>(services); Register<BatchDonateEquipmentHandler>(services);
        Register<DonateHerbHandler>(services); Register<BatchDonateHerbOneHandler>(services);
        Register<DonateOreHandler>(services); Register<BatchDonateOreHandler>(services);
        Register<DonatePillHandler>(services); Register<BatchDonatePillHandler>(services);
        Register<ClaimKunlunWeeklyHandler>(services); Register<UseKunlunReputationChestHandler>(services);
        Register<BattlefieldMenuHandler>(services); Register<BattlefieldRulesHandler>(services); Register<BattlefieldCommandsHelpHandler>(services);
        Register<BattlefieldRecordsHandler>(services); Register<ClaimBattlefieldWeeklyHandler>(services); Register<ClaimBattlefieldSeasonHandler>(services);
        Register<ClaimBattlefieldCompensationHandler>(services); Register<MeritShopHandler>(services); Register<MeritExchangeHandler>(services);
        Register<ClearBattlefieldAfkHandler>(services);
        Register<StartBattlefieldMatchHandler>(services); Register<CancelBattlefieldMatchHandler>(services);
        Register<CreateBattlefieldTeamHandler>(services); Register<InviteBattlefieldTeamHandler>(services);
        Register<AcceptBattlefieldTeamHandler>(services); Register<ShowBattlefieldTeamHandler>(services);
        Register<DisbandBattlefieldTeamHandler>(services); Register<LeaveBattlefieldTeamHandler>(services);
        Register<KickBattlefieldMemberHandler>(services); Register<FriendlyBattlefieldIntelHandler>(services);
        Register<EnemyBattlefieldIntelHandler>(services); Register<PreBattleDataHandler>(services);
        Register<MoveBattlefieldHandler>(services); Register<BattlefieldReviveHandler>(services);
        Register<BattlefieldBasicAttackHandler>(services);
        Register<ChallengeBossHandler>(services); Register<CodexHandler>(services); Register<CodexBagHandler>(services); Register<ActivateCodexHandler>(services); Register<PetHandler>(services); Register<ClaimPetHandler>(services); Register<SwitchPetHandler>(services); Register<MergePetHandler>(services); Register<FishingHandler>(services); Register<CastFishingHandler>(services); Register<ExpeditionMenuHandler>(services); Register<StartDongzhengHandler>(services); Register<StartTwilightHandler>(services); Register<ExpeditionFightHandler>(services); Register<ClaimExpeditionHandler>(services);
        Register<ImmortalBabyHandler>(services); Register<ImmortalBabyBirthHandler>(services); Register<ImmortalBabyRenameHandler>(services); Register<ImmortalBabyTrainHandler>(services); Register<ImmortalBabyFamilyJoyHandler>(services); Register<ImmortalBabyAttributesHandler>(services); Register<ImmortalBabyEquipmentHandler>(services); Register<ImmortalBabyUnequipHandler>(services); Register<ImmortalBabyPotentialHandler>(services); Register<ImmortalBabyResetPotentialHandler>(services); Register<AllocateImmortalBabyConstitutionHandler>(services); Register<AllocateImmortalBabyStrengthHandler>(services); Register<AllocateImmortalBabyEnduranceHandler>(services); Register<AllocateImmortalBabyAgilityHandler>(services); Register<ImmortalBabyJoinPartyHandler>(services);
        Register<HardDungeonListHandler>(services); Register<CreateHardPartyHandler>(services); Register<EnterHardDungeonHandler>(services); Register<ClaimHardDungeonHandler>(services); Register<ResetHardDungeonHandler>(services); Register<DisbandHardDungeonHandler>(services);
        Register<ExpeditionDungeonListHandler>(services); Register<HardExpeditionDungeonListHandler>(services); Register<CreateExpeditionDungeonPartyHandler>(services); Register<CreateHardExpeditionDungeonPartyHandler>(services); Register<EnterExpeditionDungeonHandler>(services); Register<EnterHardExpeditionDungeonHandler>(services); Register<DisbandExpeditionDungeonHandler>(services); Register<DisbandHardExpeditionDungeonHandler>(services); Register<BuyExpeditionDungeonRunHandler>(services); Register<BuyHardExpeditionDungeonRunHandler>(services); Register<ExpeditionDungeonFightHandler>(services); Register<HardExpeditionDungeonFightHandler>(services);
        Register<HeartMethodMenuHandler>(services); Register<UpgradeHeartMethodHandler>(services); Register<ConvertInsightHandler>(services); Register<UseExpeditionTokenHandler>(services); Register<BreakthroughHeartMethodHandler>(services); Register<ExchangeHeartScrollHandler>(services); Register<ExpeditionPartyHandler>(services); Register<HardDungeonFightHandler>(services); Register<ContinueChallengeHandler>(services);
    }

    private static void RegisterSocialModule(IServiceCollection services)
    {
        Register<GuildCommandHandler>(services); Register<CreateGuildHandler>(services); Register<GuildListHandler>(services); Register<JoinGuildHandler>(services); Register<GuildDonateHandler>(services); Register<LeaveGuildHandler>(services);
        Register<PartnerHandler>(services); Register<RequestPartnerHandler>(services); Register<AcceptPartnerHandler>(services); Register<DualCultivateHandler>(services); Register<BreakPartnerHandler>(services); Register<PartnerChineseHandler>(services); Register<RequestPartnerChineseHandler>(services); Register<AcceptPartnerChineseHandler>(services); Register<DualCultivateChineseHandler>(services); Register<BreakPartnerChineseHandler>(services);
        Register<ArenaHelpHandler>(services); Register<EnterArenaHandler>(services); Register<LeaveArenaHandler>(services); Register<ArenaChallengeHandler>(services); Register<CreatePartyHandler>(services); Register<InvitePartyHandler>(services); Register<AcceptPartyHandler>(services); Register<MyPartyHandler>(services); Register<LeavePartyHandler>(services); Register<DisbandPartyHandler>(services);
        Register<Rank3v3Handler>(services); Register<MatchRankHandler>(services); Register<RankLeaderboardHandler>(services);
    }

    private static void RegisterCombatAndEventModule(IServiceCollection services)
    {
        Register<UpgradeCaveHandler>(services); Register<UpgradeSpiritArrayHandler>(services); Register<SpiritVeinMenuHandler>(services); Register<ContendSpiritVeinHandler>(services); Register<SpiritVeinLeaderboardHandler>(services); Register<FarmMenuHandler>(services); Register<PlantAllFarmHandler>(services); Register<HarvestFarmHandler>(services); Register<ClaimSeedsHandler>(services); Register<ViewSpecializationHandler>(services); Register<ChooseSpecializationHandler>(services); Register<SkillsMenuHandler>(services); Register<LearnSkillHandler>(services); Register<ViewConstitutionHandler>(services); Register<AwakenConstitutionHandler>(services); Register<SwitchConstitutionHandler>(services); Register<DomainOnHandler>(services); Register<DomainOffHandler>(services); Register<UpgradeDomainHandler>(services); Register<DomainQueryHandler>(services); Register<DomainSelectHandler>(services); Register<KunlunHeartMenuHandler>(services); Register<UpgradeYuanChuHandler>(services); Register<UpgradeShenMoHandler>(services); Register<LearnDivineSkillHandler>(services); Register<SpiritRootMenuHandler>(services); Register<ViewSpiritualRootHandler>(services); Register<ViewSpiritualSkillsHandler>(services); Register<LearnSpiritualSkillHandler>(services); Register<ChooseSpiritRootHandler>(services); Register<LearnSpiritRootSkillHandler>(services); Register<ChooseVariantRootHandler>(services); Register<DaoFruitMenuHandler>(services); Register<OpenDaoFruitHandler>(services); Register<MentorshipMenuHandler>(services); Register<RequestMasterHandler>(services); Register<AcceptDiscipleHandler>(services); Register<GraduateHandler>(services); Register<UseDelayTokenHandler>(services); Register<ClaimXianqiHandler>(services); Register<NobilityListHandler>(services); Register<BuyNobilityHandler>(services); Register<MarryHandler>(services); Register<ParadiseMenuHandler>(services); Register<ParadiseDiceHandler>(services); Register<ParadiseRedPacketHandler>(services); Register<AscensionMenuHandler>(services); Register<ChaosBreakthroughHandler>(services); Register<LordAscensionHandler>(services); Register<ChooseDaoPathHandler>(services); Register<FinalAscensionHandler>(services); Register<SkipRunRingHandler>(services); Register<BindGroupFromChatHandler>(services); Register<SwitchBindGroupCommandHandler>(services);
        Register<ShopListHandler>(services); Register<WanxianShopHandler>(services); Register<BuyItemHandler>(services); Register<ExchangeSpiritCrystalHandler>(services); Register<ExchangeSpiritStoneHandler>(services); Register<ShikongTokenHandler>(services); Register<MarchChainStartHandler>(services); Register<MarchChainStopHandler>(services); Register<WildernessPkHandler>(services); Register<DuelChallengeHandler>(services); Register<DuelAcceptHandler>(services); Register<DuelAttackHandler>(services); Register<DuelForfeitHandler>(services); Register<GuildWarMenuHandler>(services); Register<GuildWarDeclareHandler>(services); Register<GuildWarBoardHandler>(services); Register<MyCharmHandler>(services); Register<CharmLeaderboardHandler>(services); Register<GiveFlowersHandler>(services); Register<XianNuMenuHandler>(services); Register<BuyXianNuHandler>(services); Register<RansomXianNuHandler>(services); Register<ReleaseXianNuHandler>(services); Register<XianNu3v3Handler>(services); Register<ForfeitCombatHandler>(services); Register<ChooseBasicSpiritRootHandler>(services); Register<ChooseVariantSpiritRootHandler>(services); Register<ZhengfaGuideHandler>(services); Register<NewbieGuideHandler>(services); Register<NewbieGiftHandler>(services); Register<NearbyPlayersHandler>(services); Register<RaidPlayerHandler>(services); Register<MyEquipmentHandler>(services); Register<EquipmentBagHandler>(services); Register<EquipmentGuideHandler>(services); Register<EquipItemHandler>(services); Register<ZhengfaRefineHandler>(services); Register<ZhengfaAffixMenuHandler>(services); Register<AffixWeaponHandler>(services); Register<AffixHatHandler>(services); Register<AffixClothesHandler>(services); Register<AffixBraceletHandler>(services); Register<AffixBeltHandler>(services); Register<AffixShoesHandler>(services); Register<MergeAffixHandler>(services); Register<SmeltEquipmentHandler>(services); Register<WashAliasHandler>(services); Register<BulkSmeltHandler>(services);
        Register<TransferMenuHandler>(services); Register<PutTransferSourceHandler>(services); Register<PutTransferTargetHandler>(services);
        Register<ClearTransferHandler>(services); Register<ExecuteTransferHandler>(services);
        Register<ArtifactMenuHandler>(services); Register<BlankForgeMenuHandler>(services);
        Register<PutBlankForgeHandler>(services); Register<ClearBlankForgeHandler>(services);
        Register<StartBlankForgeHandler>(services); Register<ForgeArtifactHandler>(services);
        Register<ForgeSetArtifactHandler>(services); Register<GrowthTransferMenuHandler>(services);
        Register<PutGrowthArtifactHandler>(services); Register<StartGrowthTransferHandler>(services);
        Register<FuseArtifactGrowthHandler>(services); Register<SetReforgeRandomHandler>(services);
        Register<SetReforgeTargetedHandler>(services); Register<EnableRefineHandler>(services); Register<DisableRefineHandler>(services); Register<EnableAffixHandler>(services); Register<DisableAffixHandler>(services); Register<EquipmentRefinePanelHandler>(services); Register<OreShopHandler>(services); Register<BuyOreHandler>(services); Register<SecretRealmHandler>(services); Register<WorldBossStatusHandler>(services); Register<WorldBossAttackHandler>(services); Register<HardMapsHandler>(services); Register<MoveHardMapHandler>(services); Register<ZodiacMenuHandler>(services); Register<ComposeZodiacHandler>(services); Register<DivineWeaponMenuHandler>(services); Register<ForgeDivineWeaponHandler>(services); Register<ExchangeTianJingHandler>(services); Register<ExchangeXianYuHandler>(services); Register<HireTokenHandler>(services); Register<UseItemHandler>(services); Register<EnemiesHandler>(services); Register<ChaseHandler>(services); Register<NameCardHandler>(services); Register<GomokuHandler>(services); Register<ImageSignInHandler>(services); Register<ReloadGameConfigHandler>(services); Register<HireMercenaryMenuHandler>(services); Register<ImageSignInStreakHandler>(services); Register<HeavenlyCourtMenuHandler>(services); Register<RegisterHeavenlyCourtHandler>(services); Register<EnterHeavenlyCourtHandler>(services); Register<HeavenlyAttackPlayerHandler>(services); Register<HeavenlyDamageBoardHandler>(services);
    }

    private static void RegisterAdminAndMarketModule(IServiceCollection services)
    {
        Register<GmHelpCommandHandler>(services); Register<GmSetLevelCommandHandler>(services); Register<GmGrantItemCommandHandler>(services); Register<GmGrantAllItemsCommandHandler>(services); Register<GmSpiritStonesCommandHandler>(services); Register<GmCultivationCommandHandler>(services); Register<GmItemListCommandHandler>(services); Register<GmLifeSkillCommandHandler>(services); Register<GmGatherTimeCommandHandler>(services); Register<GmHerbInstantCommandHandler>(services); Register<GmMineInstantCommandHandler>(services); Register<GmFarmInstantCommandHandler>(services); Register<GmLilianQuickCommandHandler>(services); Register<GmResetHerbBonusHandler>(services); Register<GmResetMineBonusHandler>(services); Register<GmResetForgeBonusHandler>(services); Register<GmResetAlchemyBonusHandler>(services);
        Register<TianjiShopMenuHandler>(services); Register<TianjiExchangeCommandHandler>(services); Register<GmTianjiPointsCommandHandler>(services);
        Register<GmAttributeCommandHandler>(services); Register<GmCombatPowerCommandHandler>(services); Register<GmDungeonTokenCommandHandler>(services); Register<GmRunCountCommandHandler>(services);
        Register<GmGrantEquipmentCommandHandler>(services); Register<GmDeleteEquipmentCommandHandler>(services); Register<GmClearEquipmentCommandHandler>(services); Register<UnequipItemCommandHandler>(services);
        Register<GmLevelUpCommandHandler>(services); Register<GmBattlefieldRankCommandHandler>(services); Register<GmBattlefieldRewardCommandHandler>(services);
        Register<KunlunTrialHomeHandler>(services); Register<KunlunTrialRulesHandler>(services); Register<KunlunTrialRecordsHandler>(services);
        Register<KunlunTrialMeritHandler>(services); Register<KunlunTrialRankHandler>(services);
        Register<KunlunTrialMatchHandler>(services); Register<KunlunTrialInstantHandler>(services);
        Register<KunlunTrialCancelHandler>(services); Register<ClearTrialAfkBanHandler>(services);
        Register<KunlunTrialEnterHandler>(services); Register<KunlunTrialMoveHandler>(services); Register<KunlunTrialReviveHandler>(services);
        Register<GmTrialEntriesHandler>(services); Register<GmTrialMeritHandler>(services); Register<GmTrialRankHandler>(services);
        Register<ConquestTokenHomeHandler>(services); Register<ConquestBuyTokenHandler>(services); Register<ConquestOpenHandler>(services);
        Register<ConquestSweepHandler>(services); Register<ConquestHireHandler>(services); Register<ConquestMercenaryMenuHandler>(services);
        Register<ConquestUseMercenaryHandler>(services); Register<ConquestOpenMercenaryHandler>(services);
        Register<ConquestSweepMercenaryHandler>(services); Register<ConquestRecordsHandler>(services);
        Register<GmConquestTokenHandler>(services); Register<GmConquestDailyHandler>(services);
        Register<ConquestBeastHomeHandler>(services); Register<ConquestBeastBattleStatusHandler>(services);
        Register<ConquestSummonHandler>(services); Register<GmConquestBeastHandler>(services);
        Register<GmAncestorSetHandler>(services);
        Register<GmSpiritualRootHandler>(services); Register<GmSpiritualAptitudeHandler>(services); Register<GmSpiritualSkillHandler>(services);
        Register<TradeHelpHandler>(services); Register<MyTradesHandler>(services); Register<CreateTradeHandler>(services); Register<TradeRequestHandler>(services); Register<AcceptTradeHandler>(services); Register<CancelTradeHandler>(services); Register<TradeMarketHelpHandler>(services); Register<MarketListHandler>(services); Register<PostSellOrderHandler>(services); Register<PostBuyOrderHandler>(services); Register<BuyMarketOrderHandler>(services); Register<MyMarketOrdersHandler>(services); Register<CancelMarketOrderHandler>(services);
    }

    private static void Register<T>(IServiceCollection services) where T : class, ICommandHandler
        => services.AddScoped<ICommandHandler, T>();
}
