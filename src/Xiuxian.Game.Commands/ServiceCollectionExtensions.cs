using Microsoft.Extensions.DependencyInjection;
using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Commands.Handlers;

namespace Xiuxian.Game.Commands;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddXiuxianCommands(this IServiceCollection services)
    {
        services.AddScoped<CommandRouter>();
        services.AddScoped<ICommandRouter>(sp => sp.GetRequiredService<CommandRouter>());

        RegisterHandler<PingCommandHandler>(services);
        RegisterHandler<HelpCommandHandler>(services);
        RegisterHandler<AnnouncementCommandHandler>(services);
        RegisterHandler<RegisterCommandHandler>(services);
        RegisterHandler<AttributeCommandHandler>(services);
        RegisterHandler<LevelUpCommandHandler>(services);
        RegisterHandler<BackpackCommandHandler>(services);
        RegisterHandler<MapCommandHandler>(services);
        RegisterHandler<MoveMapCommandHandler>(services);
        RegisterHandler<LianliCommandHandler>(services);
        RegisterHandler<EndLianliCommandHandler>(services);
        RegisterHandler<DazuoCommandHandler>(services);
        RegisterHandler<EndDazuoCommandHandler>(services);
        RegisterHandler<StatusCommandHandler>(services);
        RegisterHandler<CaveCommandHandler>(services);
        RegisterHandler<LifeSkillsCommandHandler>(services);
        RegisterHandler<MiningAreasCommandHandler>(services);
        RegisterHandler<HerbAreasCommandHandler>(services);
        RegisterHandler<MoveMineCommandHandler>(services);
        RegisterHandler<MoveHerbCommandHandler>(services);
        RegisterHandler<MineAfkCommandHandler>(services);
        RegisterHandler<EndMineCommandHandler>(services);
        RegisterHandler<HerbAfkCommandHandler>(services);
        RegisterHandler<EndHerbCommandHandler>(services);
        RegisterHandler<AlchemyBagCommandHandler>(services);
        RegisterHandler<ForgeBagCommandHandler>(services);
        RegisterHandler<AlchemyCommandHandler>(services);
        RegisterHandler<ForgeCommandHandler>(services);
        RegisterHandler<UsePillCommandHandler>(services);
        RegisterHandler<DungeonListHandler>(services);
        RegisterHandler<EnterDungeonHandler>(services);
        RegisterHandler<ClaimDungeonHandler>(services);
        RegisterHandler<RunRingHandler>(services);
        RegisterHandler<SubmitRunRingHandler>(services);
        RegisterHandler<RunRingResetHandler>(services);
        RegisterHandler<PotentialCommandHandler>(services);
        RegisterHandler<PotentialHelpCommandHandler>(services);
        RegisterHandler<PotentialRespecCommandHandler>(services);
        RegisterHandler<AllocateConstitutionHandler>(services);
        RegisterHandler<AllocateStrengthHandler>(services);
        RegisterHandler<AllocateEnduranceHandler>(services);
        RegisterHandler<AllocateAgilityHandler>(services);
        RegisterHandler<NascentSoulCommandHandler>(services);
        RegisterHandler<NascentLevelUpHandler>(services);
        RegisterHandler<NascentRefineHandler>(services);
        RegisterHandler<ExploreCommandHandler>(services);
        RegisterHandler<XianYuanCommandHandler>(services);
        RegisterHandler<IdentifyXianYuanHandler>(services);
        RegisterHandler<QueryRedNameHandler>(services);
        RegisterHandler<MyRedNameHandler>(services);
        RegisterHandler<UsePardonHandler>(services);
        RegisterHandler<GuildCommandHandler>(services);
        RegisterHandler<CreateGuildHandler>(services);
        RegisterHandler<GuildListHandler>(services);
        RegisterHandler<JoinGuildHandler>(services);
        RegisterHandler<GuildDonateHandler>(services);
        RegisterHandler<LeaveGuildHandler>(services);
        RegisterHandler<DailyCommandHandler>(services);
        RegisterHandler<DailyReminderHandler>(services);
        RegisterHandler<ClaimDailyHandler>(services);
        RegisterHandler<SignInCommandHandler>(services);
        RegisterHandler<LundaoCommandHandler>(services);
        RegisterHandler<RematchLundaoHandler>(services);
        RegisterHandler<TowerCommandHandler>(services);
        RegisterHandler<ChallengeTowerHandler>(services);
        RegisterHandler<SweepTowerHandler>(services);
        RegisterHandler<TreasureCommandHandler>(services);
        RegisterHandler<TreasureBagHandler>(services);
        RegisterHandler<EquipTreasureHandler>(services);
        RegisterHandler<UpgradeTreasureHandler>(services);
        RegisterHandler<BenmingTreasureHandler>(services);
        RegisterHandler<TreasureIntroHandler>(services);
        RegisterHandler<KunlunCommandHandler>(services);
        RegisterHandler<KunlunDonateHandler>(services);
        RegisterHandler<KunlunExchangeHandler>(services);
        RegisterHandler<KunlunCultivateHandler>(services);
        RegisterHandler<ChallengeBossHandler>(services);
        RegisterHandler<CodexHandler>(services);
        RegisterHandler<CodexBagHandler>(services);
        RegisterHandler<ActivateCodexHandler>(services);
        RegisterHandler<PetHandler>(services);
        RegisterHandler<ClaimPetHandler>(services);
        RegisterHandler<SwitchPetHandler>(services);
        RegisterHandler<MergePetHandler>(services);
        RegisterHandler<FishingHandler>(services);
        RegisterHandler<CastFishingHandler>(services);
        RegisterHandler<ExpeditionMenuHandler>(services);
        RegisterHandler<StartDongzhengHandler>(services);
        RegisterHandler<StartTwilightHandler>(services);
        RegisterHandler<ExpeditionFightHandler>(services);
        RegisterHandler<ClaimExpeditionHandler>(services);
        RegisterHandler<PartnerHandler>(services);
        RegisterHandler<RequestPartnerHandler>(services);
        RegisterHandler<AcceptPartnerHandler>(services);
        RegisterHandler<DualCultivateHandler>(services);
        RegisterHandler<BreakPartnerHandler>(services);
        RegisterHandler<ArenaHelpHandler>(services);
        RegisterHandler<EnterArenaHandler>(services);
        RegisterHandler<LeaveArenaHandler>(services);
        RegisterHandler<ArenaChallengeHandler>(services);
        RegisterHandler<CreatePartyHandler>(services);
        RegisterHandler<InvitePartyHandler>(services);
        RegisterHandler<MyPartyHandler>(services);
        RegisterHandler<LeavePartyHandler>(services);
        RegisterHandler<HardDungeonListHandler>(services);
        RegisterHandler<EnterHardDungeonHandler>(services);
        RegisterHandler<ClaimHardDungeonHandler>(services);
        RegisterHandler<Rank3v3Handler>(services);
        RegisterHandler<MatchRankHandler>(services);
        RegisterHandler<RankLeaderboardHandler>(services);
        RegisterHandler<HeartMethodMenuHandler>(services);
        RegisterHandler<UpgradeHeartMethodHandler>(services);
        RegisterHandler<ConvertInsightHandler>(services);
        RegisterHandler<UseExpeditionTokenHandler>(services);
        RegisterHandler<BreakthroughHeartMethodHandler>(services);
        RegisterHandler<ExchangeHeartScrollHandler>(services);
        RegisterHandler<ExpeditionPartyHandler>(services);
        RegisterHandler<HardDungeonFightHandler>(services);
        RegisterHandler<UpgradeCaveHandler>(services);
        RegisterHandler<UpgradeSpiritArrayHandler>(services);
        RegisterHandler<SpiritVeinMenuHandler>(services);
        RegisterHandler<ContendSpiritVeinHandler>(services);
        RegisterHandler<SpiritVeinLeaderboardHandler>(services);

        return services;
    }

    private static void RegisterHandler<T>(IServiceCollection services) where T : class, ICommandHandler
    {
        services.AddScoped<ICommandHandler, T>();
    }
}
