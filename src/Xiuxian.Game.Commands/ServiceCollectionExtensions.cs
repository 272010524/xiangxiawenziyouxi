using Microsoft.Extensions.DependencyInjection;
using Xiuxian.Game.Abstractions.Commands;
using Xiuxian.Game.Commands.Modules;

namespace Xiuxian.Game.Commands;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddXiuxianCommands(this IServiceCollection services)
    {
        services.AddScoped<CommandRouter>();
        services.AddScoped<ICommandRouter>(sp => sp.GetRequiredService<CommandRouter>());
        CommandRegistrationModules.RegisterAllModules(services);

        return services;
    }

    private static void RegisterHandler<T>(IServiceCollection services) where T : class, ICommandHandler
    {
        services.AddScoped<ICommandHandler, T>();
    }
}
