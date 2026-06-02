using Microsoft.Extensions.DependencyInjection;
using Xiuxian.Game.Abstractions.Players;
using Xiuxian.Game.Abstractions.WeChat;
using Xiuxian.Game.Core.Battlefield;
using Xiuxian.Game.Core.Kunlun.Trial;
using Xiuxian.Infrastructure.Paths;

namespace Xiuxian.Game.Tests;

internal static class BattlefieldCombatTestServices
{
    public static void AddCombatStack(IServiceCollection services)
    {
        var testRoot = Path.Combine(Path.GetTempPath(), "xiuxian-bf-" + Guid.NewGuid().ToString("N"));
        var dataPaths = new DataPaths(testRoot);
        Directory.CreateDirectory(dataPaths.EphemeralRoot);
        services.AddSingleton(dataPaths);
        services.AddSingleton<BattlefieldPendingReportStore>();
        services.AddSingleton<KunlunTrialCombatStore>();
        services.AddSingleton<IPlayerActivityService, FakePlayerActivityService>();
        services.AddScoped<BattlefieldCombatReportSender>();
        services.AddScoped<BattlefieldReportDispatchService>();
        services.AddScoped<BattlefieldCombatService>();
    }
}
