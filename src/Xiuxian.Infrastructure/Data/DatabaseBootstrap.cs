using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Xiuxian.Infrastructure.Paths;

namespace Xiuxian.Infrastructure.Data;

public static class DatabaseBootstrap
{
    public static IServiceCollection AddXiuxianDatabase(this IServiceCollection services, DataPaths paths)
    {
        var dbPath = paths.DatabaseFile;
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);

        services.AddDbContext<XiuxianDbContext>(opt =>
            opt.UseSqlite($"Data Source={dbPath}"));

        services.AddHostedService<DatabaseMigrateHostedService>();
        return services;
    }
}

internal sealed class DatabaseMigrateHostedService(
    IServiceProvider sp,
    ILogger<DatabaseMigrateHostedService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = sp.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<XiuxianDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
        logger.LogInformation("数据库已就绪");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
