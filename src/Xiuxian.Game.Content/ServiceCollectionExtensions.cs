using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Xiuxian.Game.Content;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddXiuxianContent(this IServiceCollection services)
    {
        services.AddSingleton<GameContentCatalog>();
        services.AddSingleton<GameConfigStore>();
        services.AddHostedService<GameConfigLoadHostedService>();
        return services;
    }
}

internal sealed class GameConfigLoadHostedService(GameConfigStore store, GameContentCatalog catalog) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await catalog.EnsureDefaultFilesAsync(cancellationToken);
        await store.LoadAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
