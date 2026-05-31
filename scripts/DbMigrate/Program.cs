using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Paths;

var exeDir = args.Length > 0 ? args[0] : Path.Combine(Directory.GetCurrentDirectory(), "releases");
var paths = new DataPaths(exeDir);
Console.WriteLine($"Database: {paths.DatabaseFile}");

var config = new ConfigurationBuilder()
    .AddJsonFile(paths.ConfigFile, optional: true)
    .Build();

var provider = config["Database:Provider"]?.Trim() ?? "Sqlite";
var conn = config["Database:ConnectionString"]?.Trim();
var dbPath = string.IsNullOrWhiteSpace(conn) ? paths.DatabaseFile : conn;

var optionsBuilder = new DbContextOptionsBuilder<XiuxianDbContext>();
if (provider.Equals("Postgres", StringComparison.OrdinalIgnoreCase) ||
    provider.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase) ||
    provider.Equals("Npgsql", StringComparison.OrdinalIgnoreCase))
{
    if (string.IsNullOrWhiteSpace(conn))
        throw new InvalidOperationException("Database:ConnectionString 未配置（PostgreSQL 模式）");
    optionsBuilder.UseNpgsql(conn, b => b.MigrationsAssembly(typeof(XiuxianDbContext).Assembly.FullName));
}
else
{
    Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
    optionsBuilder.UseSqlite($"Data Source={dbPath}", b => b.MigrationsAssembly(typeof(XiuxianDbContext).Assembly.FullName));
}

await using var db = new XiuxianDbContext(optionsBuilder.Options);
var all = db.Database.GetMigrations().ToList();
Console.WriteLine($"All migrations in assembly ({all.Count}):");
foreach (var m in all)
    Console.WriteLine($"  - {m}");
var applied = (await db.Database.GetAppliedMigrationsAsync()).ToList();
Console.WriteLine($"Applied migrations ({applied.Count()}):");
foreach (var m in applied)
    Console.WriteLine($"  - {m}");
var pending = await db.Database.GetPendingMigrationsAsync();
var pendingList = pending.ToList();
Console.WriteLine($"Pending migrations ({pendingList.Count}):");
foreach (var m in pendingList)
    Console.WriteLine($"  - {m}");

if (pendingList.Count == 0)
{
    Console.WriteLine("Nothing to apply.");
    return 0;
}

await db.Database.MigrateAsync();
Console.WriteLine("MigrateAsync completed.");
return 0;
