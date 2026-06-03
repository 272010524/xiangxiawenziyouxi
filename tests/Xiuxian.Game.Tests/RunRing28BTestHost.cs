using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Equipment;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.RunRing;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;

namespace Xiuxian.Game.Tests;

internal static class RunRing28BTestHost
{
    public static string CurrentWeekKey()
    {
        var cn = DateTime.UtcNow.AddHours(8);
        return $"{cn.Year}-W{System.Globalization.ISOWeek.GetWeekOfYear(cn):D2}";
    }

    public static (RunRingService Svc, XiuxianDbContext Db) Create()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(connection).Options;
        var db = new XiuxianDbContext(options);
        db.Database.EnsureCreated();
        var config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        config.LoadAsync().GetAwaiter().GetResult();
        return (new RunRingService(db, config), db);
    }

    public static string SeedPlayer(XiuxianDbContext db, RunRingService svc, int level, string? wxId = null, string? runRingJson = null,
        long boundTianJing = 0, string? nascentJson = null, string? inventoryJson = null,
        ZhengfaEquipmentData? equipment = null)
    {
        wxId ??= "u28b_" + Guid.NewGuid().ToString("N")[..8];
        var p = new PlayerEntity
        {
            WxId = wxId,
            NickName = "t",
            Level = level,
            MaxMapUnlocked = 20,
            BoundTianJing = boundTianJing,
            RunRingJson = runRingJson ?? "",
            NascentSoulJson = nascentJson ?? "",
            InventoryJson = inventoryJson ?? "{}",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        if (equipment is not null)
        {
            var flags = new PlayerFlagsState { EquipmentJson = JsonSerializer.Serialize(equipment) };
            PlayerFlagsHelper.Save(p, flags);
        }
        db!.Players.Add(p);
        db.SaveChanges();
        return wxId;
    }
}
