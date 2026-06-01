using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class RealmPhase20BoundaryTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
    private PlayerService _players = null!;
    private RealmAscensionService _realm = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        _players = RealmTestServices.CreatePlayerService(_db, _config);
        _realm = new RealmAscensionService(_db, _config);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task ExpBootstrap_1To210_IsDeterministicAcrossLoads()
    {
        var a = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        var b = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await a.LoadAsync();
        await b.LoadAsync();
        for (var lv = 1; lv <= 360; lv++)
            Assert.Equal(a.GetExpToNext(lv), b.GetExpToNext(lv));
    }

    [Fact]
    public async Task LevelUp_281To282_MissingXianqi_KeepsCultivation()
    {
        var p = await SeedAsync(281, "{}");
        p.Cultivation = _config.GetExpToNext(281) + 1;
        await _db.SaveChangesAsync();
        var before = p.Cultivation;
        var (ok, _) = await _players.TryLevelUpAsync(p.WxId);
        Assert.False(ok);
        var u = await ReloadAsync(p.WxId);
        Assert.Equal(281, u.Level);
        Assert.Equal(before, u.Cultivation);
    }

    [Fact]
    public async Task LevelUp_281To282_WithXianqi_DeductsOne()
    {
        var p = await SeedAsync(281, """{"xianqi":5}""");
        p.Cultivation = _config.GetExpToNext(281) + 1;
        await _db.SaveChangesAsync();
        var (ok, _) = await _players.TryLevelUpAsync(p.WxId);
        Assert.True(ok);
        var u = await ReloadAsync(p.WxId);
        Assert.Equal(282, u.Level);
        Assert.Equal(4, InventoryHelper.Get(InventoryHelper.Parse(u.InventoryJson), RealmItemKeys.XianQi));
    }

    [Fact]
    public void Bonus_At330_TotalIs15Percent_After329StillBelow()
    {
        Assert.True(RealmBonusCalculator.GetTotalBonusPercent(_config, 329) < 15.0);
        Assert.Equal(15.0, RealmBonusCalculator.GetTotalBonusPercent(_config, 330), 2);
    }

    [Fact]
    public void Costs_331_RequiresTripleMaterials()
    {
        var costs = RealmAscensionHelper.GetCostsForLevel(_config, 331);
        Assert.Contains(costs, c => c.ItemKey == RealmItemKeys.XianQi && c.Count == 6);
        Assert.Contains(costs, c => c.ItemKey == RealmItemKeys.DaoGuoFragment && c.Count == 6);
        Assert.Contains(costs, c => c.ItemKey == RealmItemKeys.Shenge && c.Count == 2);
    }

    [Fact]
    public void Costs_359_Requires10_10_6()
    {
        var costs = RealmAscensionHelper.GetCostsForLevel(_config, 359);
        Assert.Equal(3, costs.Count);
        Assert.Contains(costs, c => c.ItemKey == RealmItemKeys.XianQi && c.Count == 10);
        Assert.Contains(costs, c => c.ItemKey == RealmItemKeys.DaoGuoFragment && c.Count == 10);
        Assert.Contains(costs, c => c.ItemKey == RealmItemKeys.Shenge && c.Count == 6);
    }

    [Fact]
    public async Task LevelUp_360_MissingMaterials_NoPendingFlag()
    {
        var p = await SeedAsync(360, "{}");
        p.Cultivation = _config.GetExpToNext(360) + 1;
        await _db.SaveChangesAsync();
        var (ok, _) = await _players.TryLevelUpAsync(p.WxId);
        Assert.False(ok);
        var u = await ReloadAsync(p.WxId);
        Assert.Equal(360, u.Level);
        Assert.False(PlayerFlagsHelper.Load(u).PendingAncestorChoice);
    }

    [Fact]
    public async Task LevelUp_360_EnoughMaterials_SetsPending_Stays360()
    {
        var p = await SeedAsync(360, """{"xianqi":10,"dao_guo_fragment":10,"shenge":6}""");
        p.Cultivation = _config.GetExpToNext(360) + 1;
        await _db.SaveChangesAsync();
        var (ok, reply) = await _players.TryLevelUpAsync(p.WxId);
        Assert.False(ok);
        Assert.Contains("祖神", reply ?? "");
        var u = await ReloadAsync(p.WxId);
        Assert.Equal(360, u.Level);
        Assert.True(PlayerFlagsHelper.Load(u).PendingAncestorChoice);
        Assert.Equal(10, InventoryHelper.Get(InventoryHelper.Parse(u.InventoryJson), RealmItemKeys.XianQi));
    }

    [Fact]
    public async Task LevelUp_360_PendingRepeatUpgrade_DoesNotConsumeMaterials()
    {
        var inv = """{"xianqi":10,"dao_guo_fragment":10,"shenge":6}""";
        var p = await SeedAsync(360, inv);
        p.Cultivation = _config.GetExpToNext(360) + 1;
        var flags = PlayerFlagsHelper.Load(p);
        flags.PendingAncestorChoice = true;
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();
        await _players.TryLevelUpAsync(p.WxId);
        var u = await ReloadAsync(p.WxId);
        Assert.Equal(10, InventoryHelper.Get(InventoryHelper.Parse(u.InventoryJson), RealmItemKeys.XianQi));
    }

    [Fact]
    public async Task AncestorChoice_InvalidPath_NoDeductNoLevelUp()
    {
        var p = await SeedAsync(360, """{"xianqi":10,"dao_guo_fragment":10,"shenge":6}""");
        p.Cultivation = _config.GetExpToNext(360) + 1;
        var flags = PlayerFlagsHelper.Load(p);
        flags.PendingAncestorChoice = true;
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();
        var (ok, _) = await _realm.ChooseAncestorAsync(p.WxId, "非法道途");
        Assert.False(ok);
        var u = await ReloadAsync(p.WxId);
        Assert.Equal(360, u.Level);
        Assert.Equal(10, InventoryHelper.Get(InventoryHelper.Parse(u.InventoryJson), RealmItemKeys.XianQi));
    }

    [Fact]
    public async Task AncestorChoice_Destroyer_GrantsDestructionOrigin()
    {
        var p = await SeedAsync(360, """{"xianqi":10,"dao_guo_fragment":10,"shenge":6}""");
        p.Cultivation = _config.GetExpToNext(360) + 1;
        var flags = PlayerFlagsHelper.Load(p);
        flags.PendingAncestorChoice = true;
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();
        var (ok, _) = await _realm.ChooseAncestorAsync(p.WxId, "灭世祖魔");
        Assert.True(ok);
        var u = await ReloadAsync(p.WxId);
        Assert.Equal(RealmItemKeys.AncestorPathDestroyer, PlayerFlagsHelper.Load(u).RealmBranch);
        Assert.True(InventoryHelper.Get(InventoryHelper.Parse(u.InventoryJson), RealmItemKeys.DestructionOrigin) >= 1);
    }

    [Fact]
    public async Task AncestorChoice_AlreadyChosen_NoDuplicateReward()
    {
        var p = await SeedAsync(361, """{"xianqi":10,"dao_guo_fragment":10,"shenge":6,"chuangshi_benyuan":1}""");
        var flags = PlayerFlagsHelper.Load(p);
        flags.RealmBranch = RealmItemKeys.AncestorPathCreator;
        flags.PendingAncestorChoice = false;
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();
        var (ok, _) = await _realm.ChooseAncestorAsync(p.WxId, "创世祖神");
        Assert.False(ok);
        var u = await ReloadAsync(p.WxId);
        Assert.Equal(1, InventoryHelper.Get(InventoryHelper.Parse(u.InventoryJson), RealmItemKeys.CreationOrigin));
    }

    [Fact]
    public async Task LevelUp_361To362_NoMaterials_OnlyExp()
    {
        var p = await SeedAsync(361, "{}");
        var flags = PlayerFlagsHelper.Load(p);
        flags.RealmBranch = RealmItemKeys.AncestorPathCreator;
        PlayerFlagsHelper.Save(p, flags);
        p.Cultivation = 500_000_000;
        await _db.SaveChangesAsync();
        var (ok, _) = await _players.TryLevelUpAsync(p.WxId);
        Assert.True(ok);
        var u = await ReloadAsync(p.WxId);
        Assert.Equal(362, u.Level);
        Assert.Empty(RealmAscensionHelper.GetCostsForLevel(_config, 362));
    }

    [Fact]
    public void AncestorStats_IdempotentCalc_NoDoubleStack()
    {
        var p = new PlayerEntity
        {
            WxId = "wx-idem",
            Level = 365,
            PotConstitution = 20,
            PotStrength = 20,
            PotEndurance = 20,
            PotAgility = 20,
            PlayerFlagsJson = JsonSerializer.Serialize(new PlayerFlagsState
            {
                RealmBranch = RealmItemKeys.AncestorPathCreator
            })
        };
        var a = AttributeCalculator.CalcCombatStats(p, _config);
        var b = AttributeCalculator.CalcCombatStats(p, _config);
        Assert.Equal(a, b);
    }

    [Fact]
    public void Display_LegacyPlayer_NoRealmBranch_DoesNotThrow()
    {
        var text = RealmDisplayResolver.Resolve(_config, 50, null);
        Assert.Contains("通灵境", text);
    }

    [Fact]
    public void Display_Level1_ContainsJingCharacter()
    {
        var text = RealmDisplayResolver.Resolve(_config, 1, null);
        Assert.Contains("觉醒", text);
    }

    [Fact]
    public void Costs_Level100_IsEmpty()
    {
        Assert.Empty(RealmAscensionHelper.GetCostsForLevel(_config, 100));
    }

    private async Task<PlayerEntity> SeedAsync(int level, string inventory)
    {
        var p = new PlayerEntity
        {
            WxId = $"wx-b-{level}-{Guid.NewGuid():N}",
            NickName = "边界",
            Level = level,
            RealmName = "测",
            Cultivation = 0,
            InventoryJson = inventory,
            PlayerFlagsJson = JsonSerializer.Serialize(new PlayerFlagsState { BasicRootChosen = true }),
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        _db.Players.Add(p);
        await _db.SaveChangesAsync();
        return p;
    }

    private async Task<PlayerEntity> ReloadAsync(string wxId) =>
        await _db.Players.FirstAsync(x => x.WxId == wxId);
}
