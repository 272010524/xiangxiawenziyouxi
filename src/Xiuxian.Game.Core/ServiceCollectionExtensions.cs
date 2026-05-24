using Microsoft.Extensions.DependencyInjection;
using Xiuxian.Game.Abstractions.Cave;
using Xiuxian.Game.Abstractions.SpiritVein;
using Xiuxian.Game.Abstractions.Arena;
using Xiuxian.Game.Abstractions.Daily;
using Xiuxian.Game.Abstractions.Expedition;
using Xiuxian.Game.Abstractions.HeartMethods;
using Xiuxian.Game.Abstractions.HardDungeons;
using Xiuxian.Game.Abstractions.Partner;
using Xiuxian.Game.Abstractions.Rank;
using Xiuxian.Game.Abstractions.Team;
using Xiuxian.Game.Abstractions.Dungeons;
using Xiuxian.Game.Abstractions.Guild;
using Xiuxian.Game.Abstractions.Fishing;
using Xiuxian.Game.Abstractions.Kunlun;
using Xiuxian.Game.Abstractions.MapBoss;
using Xiuxian.Game.Abstractions.Pets;
using Xiuxian.Game.Abstractions.Tower;
using Xiuxian.Game.Abstractions.Treasures;
using Xiuxian.Game.Abstractions.LifeSkills;
using Xiuxian.Game.Abstractions.Lundao;
using Xiuxian.Game.Abstractions.NascentSoul;
using Xiuxian.Game.Abstractions.Players;
using Xiuxian.Game.Abstractions.Potential;
using Xiuxian.Game.Abstractions.Pvp;
using Xiuxian.Game.Abstractions.RunRing;
using Xiuxian.Game.Core.Cave;
using Xiuxian.Game.Core.SpiritVein;
using Xiuxian.Game.Core.Daily;
using Xiuxian.Game.Core.Dungeons;
using Xiuxian.Game.Core.Guild;
using Xiuxian.Game.Core.LifeSkills;
using Xiuxian.Game.Core.Arena;
using Xiuxian.Game.Core.Expedition;
using Xiuxian.Game.Core.Fishing;
using Xiuxian.Game.Core.HeartMethods;
using Xiuxian.Game.Core.HardDungeons;
using Xiuxian.Game.Core.Partner;
using Xiuxian.Game.Core.Rank;
using Xiuxian.Game.Core.Team;
using Xiuxian.Game.Core.Kunlun;
using Xiuxian.Game.Core.MapBoss;
using Xiuxian.Game.Core.Pets;
using Xiuxian.Game.Core.Lundao;
using Xiuxian.Game.Core.Tower;
using Xiuxian.Game.Core.Treasures;
using Xiuxian.Game.Core.NascentSoul;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Potential;
using Xiuxian.Game.Core.Pvp;
using Xiuxian.Game.Core.RunRing;

namespace Xiuxian.Game.Core;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddXiuxianGameCore(this IServiceCollection services)
    {
        services.AddScoped<IPlayerService, PlayerService>();
        services.AddScoped<ILifeSkillService, LifeSkillService>();
        services.AddScoped<IDungeonService, DungeonService>();
        services.AddScoped<IRunRingService, RunRingService>();
        services.AddScoped<IPotentialService, PotentialService>();
        services.AddScoped<INascentSoulService, NascentSoulService>();
        services.AddScoped<IPvpService, PvpService>();
        services.AddScoped<IGuildService, GuildService>();
        services.AddScoped<IDailyService, DailyService>();
        services.AddScoped<ILundaoService, LundaoService>();
        services.AddScoped<ITowerService, TowerService>();
        services.AddScoped<ITreasureService, TreasureService>();
        services.AddScoped<IKunlunService, KunlunService>();
        services.AddScoped<IMapBossService, MapBossService>();
        services.AddScoped<IPetService, PetService>();
        services.AddScoped<IFishingService, FishingService>();
        services.AddScoped<IExpeditionService, ExpeditionService>();
        services.AddScoped<IPartnerService, PartnerService>();
        services.AddScoped<IArenaService, ArenaService>();
        services.AddScoped<ITeamService, TeamService>();
        services.AddScoped<IHardDungeonService, HardDungeonService>();
        services.AddScoped<IRank3v3Service, Rank3v3Service>();
        services.AddScoped<IHeartMethodService, HeartMethodService>();
        services.AddScoped<ISpiritVeinService, SpiritVeinService>();
        services.AddScoped<ICaveService, CaveService>();
        return services;
    }
}
