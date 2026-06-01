using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Content;
using Xiuxian.Game.Abstractions.Admin;
using Xiuxian.Game.Abstractions.Endgame;
using Xiuxian.Game.Core.Admin;
using Xiuxian.Game.Core.Combat;
using Xiuxian.Game.Core.Equipment;
using Xiuxian.Game.Core.Gm;
using Xiuxian.Game.Core.Players;
using Xiuxian.Game.Core.Tianji;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class GmOpsPhase204Tests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
    private GmOpsService _gm = null!;
    private TianjiShopService _tianji = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        _gm = new GmOpsService(_db, _config, new PlayerAdminService(_db, _config, new FixedEndgame()));
        _tianji = new TianjiShopService(_db, _config);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task GmAttribute_RejectedForNonGm()
    {
        await SeedPlayer("u1", isGm: false);
        var (ok, _) = await _gm.AdjustAttributeAsync("u1", "u1", "攻击", "增加", 100);
        Assert.False(ok);
    }

    [Fact]
    public async Task GmAttribute_AppliesForGm()
    {
        await SeedPlayer("gm1", isGm: true);
        var (ok, _) = await _gm.AdjustAttributeAsync("gm1", "自己", "攻击", "设置", 50);
        Assert.True(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "gm1");
        var flags = PlayerFlagsHelper.Load(p);
        Assert.Equal(50, flags.GmAttributeAdjustments["atk"]);
        var (_, atk, _, _, _, _, _) = AttributeCalculator.CalcCombatStats(p, _config);
        Assert.True(atk >= 50);
    }

    [Fact]
    public async Task TianjiExchange_FailsWhenInsufficientPoints()
    {
        await SeedPlayer("p1", isGm: false, tianji: 0);
        var (ok, reply) = await _tianji.ExchangeAsync("p1", 1, 1);
        Assert.False(ok);
        Assert.Contains("不足", reply);
        var p = await _db.Players.FirstAsync(x => x.WxId == "p1");
        Assert.Equal(0, PlayerFlagsHelper.Load(p).TianjiPoints);
    }

    [Fact]
    public async Task NormalEquipmentGenerator_NeverEx()
    {
        Assert.True(_config.IsNormalEquipmentActive);
        for (var i = 0; i < 30; i++)
        {
            var e = NormalEquipmentGenerator.Generate(_config, "1", "weapon");
            Assert.NotEqual("EX", e.Grade, StringComparer.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task GmGrantEquipment_AddsToBag()
    {
        await SeedPlayer("gm2", isGm: true);
        var forge = new NormalEquipmentForgeService(_db, _config);
        var (ok, _) = await forge.GmGrantEquipmentAsync("gm2", "自己", "1", "A", "武器");
        Assert.True(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "gm2");
        var data = EquipmentStateHelper.Load(p);
        Assert.NotEmpty(data.Bag);
    }

    private async Task SeedPlayer(string wxId, bool isGm, int tianji = 0)
    {
        var flags = new PlayerFlagsState { IsGm = isGm, TianjiPoints = tianji, BasicRootChosen = true };
        _db.Players.Add(new PlayerEntity
        {
            WxId = wxId,
            NickName = wxId,
            Level = 50,
            RealmName = "测试",
            PlayerFlagsJson = System.Text.Json.JsonSerializer.Serialize(flags),
            PotStrength = 10,
            PotConstitution = 10,
            PotEndurance = 10,
            PotAgility = 10,
        });
        await _db.SaveChangesAsync();
    }

    private sealed class FixedEndgame : IEndgameService
    {
        public Task<int> GetMaxLevelAsync(string wxId, CancellationToken cancellationToken = default) => Task.FromResult(999);
        public Task<string?> GetLevelCapMessageAsync(string wxId, CancellationToken cancellationToken = default) => Task.FromResult<string?>(null);
        public Task<string> ShowAscensionAsync(string wxId, CancellationToken cancellationToken = default) => Task.FromResult("");
        public Task<(bool Ok, string Reply)> BreakthroughAsync(string wxId, string stageKey, CancellationToken cancellationToken = default) => Task.FromResult((false, ""));
        public Task<(bool Ok, string Reply)> ChoosePathAsync(string wxId, string pathLabel, CancellationToken cancellationToken = default) => Task.FromResult((false, ""));
    }
}
