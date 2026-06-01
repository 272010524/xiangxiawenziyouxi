using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Equipment;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

[Collection("Phase204Equipment")]
public sealed class EquipmentForgePhase22ATests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
    private NormalEquipmentForgeService _forge = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        _forge = new NormalEquipmentForgeService(_db, _config);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task GmGrant_EX_Rejected()
    {
        await SeedGm("gm1");
        var (ok, _) = await _forge.GmGrantEquipmentAsync("gm1", "自己", "1", "EX", "武器");
        Assert.False(ok);
    }

    [Fact]
    public async Task GmGrant_GoesToBag_NotEquipped()
    {
        var wx = "eq-bag-" + Guid.NewGuid().ToString("N")[..8];
        await SeedGm(wx);
        var (ok, _) = await _forge.GmGrantEquipmentAsync(wx, "自己", "1", "A", "武器");
        Assert.True(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == wx);
        var data = EquipmentStateHelper.Load(p);
        var granted = data.Bag.Single(e => e.Grade == "A" && e.Slot == "weapon");
        Assert.False(data.Equipped.ContainsValue(granted.Id));
    }

    [Fact]
    public async Task EquipAndUnequip_StateRoundTrip()
    {
        var wx = "eq-wear-" + Guid.NewGuid().ToString("N")[..8];
        await SeedGm(wx);
        await _forge.GmGrantEquipmentAsync(wx, "自己", "1", "S", "武器");
        var p = await _db.Players.FirstAsync(x => x.WxId == wx);
        var data = EquipmentStateHelper.Load(p);
        var entry = data.Bag[0];
        data.Equipped[entry.Slot] = entry.Id;
        EquipmentStateHelper.Save(p, data);
        await _db.SaveChangesAsync();
        Assert.True(EquipmentStateHelper.Load(p).Equipped.ContainsValue(entry.Id));
        var (ok, _) = await _forge.UnequipAsync(wx, 1);
        Assert.True(ok);
        Assert.False(EquipmentStateHelper.Load(await _db.Players.FirstAsync(x => x.WxId == wx)).Equipped.ContainsValue(entry.Id));
    }

    [Fact]
    public async Task GmDelete_Equipped_Rejected()
    {
        await SeedGm("gm4");
        await _forge.GmGrantEquipmentAsync("gm4", "自己", "1", "B", "武器");
        var p = await _db.Players.FirstAsync(x => x.WxId == "gm4");
        var data = EquipmentStateHelper.Load(p);
        var entry = data.Bag[0];
        data.Equipped[entry.Slot] = entry.Id;
        EquipmentStateHelper.Save(p, data);
        await _db.SaveChangesAsync();
        var (ok, msg) = await _forge.GmDeleteEquipmentAsync("gm4", "自己", 1);
        Assert.False(ok);
        Assert.Contains("取下", msg);
    }

    [Fact]
    public async Task Forge_MultipleRolls_NeverEx()
    {
        await SeedGm("p4");
        for (var i = 0; i < 20; i++)
        {
            var e = NormalEquipmentGenerator.Generate(_config, "1", "weapon");
            Assert.NotEqual("EX", e.Grade, StringComparer.OrdinalIgnoreCase);
        }
    }

    private async Task SeedGm(string wxId)
    {
        var flags = new PlayerFlagsState { IsGm = true, BasicRootChosen = true };
        _db.Players.Add(new PlayerEntity
        {
            WxId = wxId,
            NickName = wxId,
            Level = 50,
            Energy = 999,
            InventoryJson = "{\"xuantie\":9999}",
            PlayerFlagsJson = System.Text.Json.JsonSerializer.Serialize(flags),
            PotStrength = 10,
            PotConstitution = 10,
            PotEndurance = 10,
            PotAgility = 10,
        });
        await _db.SaveChangesAsync();
    }
}
