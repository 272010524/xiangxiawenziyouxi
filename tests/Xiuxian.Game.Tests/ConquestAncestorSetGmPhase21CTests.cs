using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Conquest;
using Xiuxian.Game.Core.Equipment;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class ConquestAncestorSetGmPhase21CTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
    private ConquestAncestorSetGmOps _gm = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        _gm = new ConquestAncestorSetGmOps(_db, _config, NullLogger<ConquestAncestorSetGmOps>.Instance);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Gm_Random_Grants_To_Bag()
    {
        await SeedAsync("gm1", isGm: true);
        await SeedAsync("tgt1", isGm: false);
        var (ok, reply) = await _gm.GrantAsync("gm1", "tgt1", "随机", default);
        Assert.True(ok);
        Assert.Contains("祖神套装", reply);
        var p = await _db.Players.FirstAsync(x => x.WxId == "tgt1");
        Assert.Contains(EquipmentStateHelper.Load(p).Bag, e => e.SetKey == "ancestor_set");
    }

    [Fact]
    public async Task Gm_Weapon_Part_Matches()
    {
        await SeedAsync("gm2", isGm: true);
        await SeedAsync("tgt2", isGm: false);
        var (ok, _) = await _gm.GrantAsync("gm2", "tgt2", "武器", default);
        Assert.True(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "tgt2");
        var entry = EquipmentStateHelper.Load(p).Bag.First(e => e.SetKey == "ancestor_set");
        Assert.Equal("武器", entry.PartCn);
        Assert.Equal("weapon", entry.Slot);
    }

    [Fact]
    public async Task NonGm_Rejected()
    {
        await SeedAsync("u1", isGm: false);
        var (ok, reply) = await _gm.GrantAsync("u1", "u1", "随机", default);
        Assert.False(ok);
        Assert.Contains("GM", reply);
    }

    private async Task SeedAsync(string wxId, bool isGm)
    {
        _db.Players.Add(new PlayerEntity
        {
            WxId = wxId,
            NickName = wxId,
            Level = 200,
            InventoryJson = "{}",
            PlayerFlagsJson = JsonSerializer.Serialize(new PlayerFlagsState { IsGm = isGm }),
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync();
    }
}
