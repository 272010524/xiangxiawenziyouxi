using Microsoft.EntityFrameworkCore;

using Microsoft.Extensions.Configuration;

using Microsoft.Extensions.DependencyInjection;

using Microsoft.Extensions.Hosting;

using Microsoft.Extensions.Logging;

using Xiuxian.Infrastructure.Locking;

using Xiuxian.Infrastructure.Paths;



namespace Xiuxian.Infrastructure.Data;



public static class DatabaseBootstrap

{

    public static IServiceCollection AddXiuxianDatabase(

        this IServiceCollection services,

        DataPaths paths,

        IConfiguration configuration)

    {

        var provider = configuration["Database:Provider"]?.Trim() ?? "Sqlite";

        var conn = configuration["Database:ConnectionString"]?.Trim();



        services.AddScoped<Dedup.MessageDedupService>();

        services.AddSingleton<IDistributedLockService, DistributedLockService>();



        services.AddDbContext<XiuxianDbContext>(opt =>

        {

            if (provider.Equals("Postgres", StringComparison.OrdinalIgnoreCase) ||

                provider.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase) ||

                provider.Equals("Npgsql", StringComparison.OrdinalIgnoreCase))

            {

                if (string.IsNullOrWhiteSpace(conn))

                    throw new InvalidOperationException("Database:ConnectionString 未配置（PostgreSQL 模式）");

                opt.UseNpgsql(conn);

            }

            else

            {

                var dbPath = string.IsNullOrWhiteSpace(conn) ? paths.DatabaseFile : conn;

                Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);

                opt.UseSqlite($"Data Source={dbPath}");

            }

        });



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

        var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
        if (pending.Count > 0)
            logger.LogInformation("Applying {Count} pending migration(s): {Ids}", pending.Count, string.Join(", ", pending));

        await db.Database.MigrateAsync(cancellationToken);

        var applied = await db.Database.GetAppliedMigrationsAsync(cancellationToken);
        logger.LogInformation("数据库已就绪，当前迁移版本 {MigrationId}", applied.LastOrDefault() ?? "(none)");
    }



    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

}

