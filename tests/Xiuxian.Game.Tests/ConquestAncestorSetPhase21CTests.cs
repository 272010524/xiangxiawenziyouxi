using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Abstractions.Conquest;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Conquest;
using Xiuxian.Game.Core.Equipment;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class ConquestAncestorSetPhase21CTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
    private ConquestBeastService _beast = null!;
    private IConquestTokenService _conquest = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        Assert.True(_config.IsConquestAncestorSetActive);
        _beast = new ConquestBeastService(_db, _config);
        var partStore = new ConquestBeastParticipationStore();
        var participation = new ConquestBeastParticipationService(_db, _config, partStore);
        _conquest = new ConquestTokenService(_db, _config, _beast, participation, NullLogger<ConquestTokenService>.Instance);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public void Generator_AllSixParts_CanCreate()
    {
        foreach (var part in _config.ConquestAncestorSetRules.Set.Parts)
        {
            var entry = ConquestAncestorSetGenerator.Create(_config, _config.ConquestAncestorSetRules, part);
            Assert.Equal(part, entry.PartCn);
            Assert.Equal("ancestor_set", entry.SetKey);
            Assert.Equal("祖神套装", entry.SetName);
            Assert.False(string.IsNullOrWhiteSpace(entry.Name));
        }
    }

    [Fact]
    public void ShouldDrop_Pity_Forces_OnThreshold()
    {
        var beast = new ConquestBeastState { AncestorDropWinsSincePity = 100 };
        Assert.True(ConquestAncestorSetDropService.ShouldDrop(beast, _config.ConquestAncestorSetRules));
    }

    [Fact]
    public async Task Loss_DoesNotDrop_OrIncrementPity()
    {
        await SeedAsync("c21c1", mercenary: 1, level: 1, pity: 0);
        var p = await _db.Players.FirstAsync(x => x.WxId == "c21c1");
        var flags = PlayerFlagsHelper.Load(p);
        ConquestTokenStateHelper.Load(flags).TokenLevel = 20;
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();
        var bagBefore = EquipmentStateHelper.Load(p).Bag.Count;
        var (ok, reply) = await _conquest.UseMercenaryAsync("c21c1");
        Assert.True(ok);
        Assert.Contains("失败", reply);
        p = await _db.Players.FirstAsync(x => x.WxId == "c21c1");
        Assert.Equal(bagBefore, EquipmentStateHelper.Load(p).Bag.Count);
        Assert.Equal(0, ConquestBeastStateHelper.Load(PlayerFlagsHelper.Load(p)).AncestorDropWinsSincePity);
        Assert.DoesNotContain("祖神套装", reply);
    }

    [Fact]
    public async Task Win_Pity_DropsToEquipmentBag_NotAutoEquipped()
    {
        await SeedAsync("c21c2", mercenary: 1, level: 200, pity: 99);
        var p = await _db.Players.FirstAsync(x => x.WxId == "c21c2");
        var (ok, reply) = await _conquest.UseMercenaryAsync("c21c2");
        Assert.True(ok);
        Assert.Contains("祖神套装", reply);
        p = await _db.Players.FirstAsync(x => x.WxId == "c21c2");
        var data = EquipmentStateHelper.Load(p);
        Assert.Contains(data.Bag, e => e.SetKey == "ancestor_set");
        Assert.DoesNotContain(data.Equipped.Values, id => data.Bag.Any(b => b.Id == id && b.SetKey == "ancestor_set"));
        var beast = ConquestBeastStateHelper.Load(PlayerFlagsHelper.Load(p));
        Assert.Equal(0, beast.AncestorDropWinsSincePity);
        Assert.NotEmpty(beast.AncestorDrops);
        Assert.DoesNotContain("\"pets\"", p.PlayerFlagsJson, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Drop_Name_From_Config_Pool()
    {
        var entry = ConquestAncestorSetGenerator.Create(_config, _config.ConquestAncestorSetRules, "武器");
        var pool = _config.ConquestAncestorSetRules.NamePools["武器"];
        Assert.Contains(entry.Name, pool);
    }

    [Fact]
    public void Entry_Has_Ancestor_Quality_NoSetCombatHook()
    {
        var entry = ConquestAncestorSetGenerator.Create(_config, _config.ConquestAncestorSetRules, "手镯");
        Assert.Equal("ancestor", entry.Quality);
        Assert.Equal("conquest_ancestor", entry.Source);
        Assert.Equal("SSS", entry.Grade);
    }

    private async Task SeedAsync(string wxId, int mercenary, int level, int pity)
    {
        _db.Players.Add(new PlayerEntity
        {
            WxId = wxId,
            NickName = wxId,
            Level = level,
            PotConstitution = 80,
            PotStrength = 80,
            PotEndurance = 80,
            PotAgility = 80,
            InventoryJson = "{}",
            PlayerFlagsJson = JsonSerializer.Serialize(new PlayerFlagsState
            {
                ConquestBeast = new ConquestBeastState { AncestorDropWinsSincePity = pity }
            }),
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync();
        var p = await _db.Players.FirstAsync(x => x.WxId == wxId);
        var flags = PlayerFlagsHelper.Load(p);
        var c = ConquestTokenStateHelper.Load(flags);
        c.DailyResetKey = ConquestTokenStateHelper.DailyKey(DateTimeOffset.UtcNow, _config.ConquestTokenRules.ResetHour);
        c.MercenaryAvailable = mercenary;
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();
    }
}
