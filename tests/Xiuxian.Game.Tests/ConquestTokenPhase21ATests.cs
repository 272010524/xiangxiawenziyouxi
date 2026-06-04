using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Abstractions.Conquest;
using Xiuxian.Game.Abstractions.Expedition;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Conquest;
using Xiuxian.Game.Core.Expedition;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class ConquestTokenPhase21ATests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
    private IConquestTokenService _conquest = null!;
    private ConquestTokenGmOps _gm = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<XiuxianDbContext>().UseSqlite(_connection).Options;
        _db = new XiuxianDbContext(options);
        await _db.Database.EnsureCreatedAsync();
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
        Assert.True(_config.IsConquestTokenActive);
        var beast = new ConquestBeastService(_db, _config);
        var partStore = new ConquestBeastParticipationStore();
        var participation = new ConquestBeastParticipationService(_db, _config, partStore);
        _conquest = new ConquestTokenService(_db, _config, beast, participation, NullLogger<ConquestTokenService>.Instance);
        _gm = new ConquestTokenGmOps(_db, _config, NullLogger<ConquestTokenGmOps>.Instance);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Home_ShowsTokenAndDaily()
    {
        await SeedAsync("wx1", tokens: 5, tianjing: 0);
        var text = await _conquest.ShowHomeAsync("wx1");
        Assert.Contains("征伐令", text);
        Assert.Contains("5", text);
        Assert.Contains("300", text);
    }

    [Fact]
    public async Task Buy_1200Tianjing_PerToken()
    {
        await SeedAsync("wx1", tianjing: 5000);
        var (ok, _) = await _conquest.BuyTokensAsync("wx1", 2);
        Assert.True(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        Assert.Equal(2600, p.TianJing);
        Assert.Equal(2, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "zhengfaling"));
    }

    [Fact]
    public async Task Buy_FailsWithoutDeduct_WhenInsufficientTianjing()
    {
        await SeedAsync("wx1", tianjing: 100);
        var (ok, reply) = await _conquest.BuyTokensAsync("wx1", 1);
        Assert.False(ok);
        Assert.Contains("天晶", reply);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        Assert.Equal(100, p.TianJing);
        Assert.Equal(0, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "zhengfaling"));
    }

    [Fact]
    public async Task Open_ConsumesOneTokenAndOneDaily()
    {
        await SeedAsync("wx1", tokens: 3);
        var (ok, _) = await _conquest.OpenAsync("wx1");
        Assert.True(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        Assert.Equal(2, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "zhengfaling"));
        var c = ConquestTokenStateHelper.Load(PlayerFlagsHelper.Load(p));
        Assert.Equal(1, c.DailyUsed);
    }

    [Fact]
    public async Task Sweep10_ConsumesTenEach()
    {
        await SeedAsync("wx1", tokens: 20);
        var (ok, _) = await _conquest.SweepAsync("wx1", 10);
        Assert.True(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        Assert.Equal(10, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "zhengfaling"));
        Assert.Equal(10, ConquestTokenStateHelper.Load(PlayerFlagsHelper.Load(p)).DailyUsed);
    }

    [Fact]
    public async Task Sweep_Over100_Fails()
    {
        await SeedAsync("wx1", tokens: 200);
        var (ok, _) = await _conquest.SweepAsync("wx1", 101);
        Assert.False(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        Assert.Equal(200, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "zhengfaling"));
        Assert.Equal(0, ConquestTokenStateHelper.Load(PlayerFlagsHelper.Load(p)).DailyUsed);
    }

    [Fact]
    public async Task Sweep_ExceedsDaily_FailsWithoutDeduct()
    {
        await SeedAsync("wx1", tokens: 500);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var flags = PlayerFlagsHelper.Load(p);
        var c = ConquestTokenStateHelper.Load(flags);
        c.DailyResetKey = ConquestTokenStateHelper.DailyKey(DateTimeOffset.UtcNow, 0);
        c.DailyUsed = 295;
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();
        var (ok, reply) = await _conquest.SweepAsync("wx1", 10);
        Assert.False(ok);
        Assert.Contains("剩余", reply);
        p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        Assert.Equal(500, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "zhengfaling"));
        Assert.Equal(295, ConquestTokenStateHelper.Load(PlayerFlagsHelper.Load(p)).DailyUsed);
    }

    [Fact]
    public async Task Sweep_ExceedsTokens_FailsWithoutDeduct()
    {
        await SeedAsync("wx1", tokens: 5);
        var (ok, _) = await _conquest.SweepAsync("wx1", 10);
        Assert.False(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        Assert.Equal(5, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "zhengfaling"));
    }

    [Fact]
    public async Task DailyReset_ClearsUsed()
    {
        await SeedAsync("wx1", tokens: 1);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var flags = PlayerFlagsHelper.Load(p);
        var c = ConquestTokenStateHelper.Load(flags);
        c.DailyResetKey = "2020-01-01";
        c.DailyUsed = 300;
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();
        Assert.True((await _conquest.OpenAsync("wx1")).Ok);
        p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        c = ConquestTokenStateHelper.Load(PlayerFlagsHelper.Load(p));
        Assert.Equal(1, c.DailyUsed);
    }

    [Fact]
    public async Task Hire_ConsumesTokensAndDaily()
    {
        await SeedAsync("wx1", tokens: 10);
        var (ok, _) = await _conquest.HireAsync("wx1", 3, null);
        Assert.True(ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        Assert.Equal(7, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "zhengfaling"));
        var c = ConquestTokenStateHelper.Load(PlayerFlagsHelper.Load(p));
        Assert.Equal(3, c.DailyUsed);
        Assert.Equal(3, c.MercenaryAvailable);
    }

    [Fact]
    public async Task UseMercenary_GrantsRewardWithoutToken()
    {
        await SeedAsync("wx1", tokens: 0);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var flags = PlayerFlagsHelper.Load(p);
        var c = ConquestTokenStateHelper.Load(flags);
        c.DailyResetKey = ConquestTokenStateHelper.DailyKey(DateTimeOffset.UtcNow, 0);
        c.MercenaryAvailable = 1;
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();
        var cultBefore = p.Cultivation;
        var (useOk, useReply) = await _conquest.UseMercenaryAsync("wx1");
        Assert.True(useOk, useReply);
        p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        Assert.Equal(0, ConquestTokenStateHelper.Load(PlayerFlagsHelper.Load(p)).MercenaryAvailable);
        Assert.True(p.Cultivation > cultBefore || InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "lingcao") > 0);
    }

    [Fact]
    public async Task UseMercenary_DoesNotConsumeHireeDailyLimit()
    {
        await SeedAsync("issuer", tokens: 5);
        await SeedAsync("hiree", tokens: 0);
        Assert.True((await _conquest.HireAsync("issuer", 1, "hiree")).Ok);
        var hiree = await _db.Players.FirstAsync(x => x.WxId == "hiree");
        Assert.Equal(0, ConquestTokenStateHelper.Load(PlayerFlagsHelper.Load(hiree)).DailyUsed);
        Assert.True((await _conquest.UseMercenaryAsync("hiree")).Ok);
        hiree = await _db.Players.FirstAsync(x => x.WxId == "hiree");
        Assert.Equal(0, ConquestTokenStateHelper.Load(PlayerFlagsHelper.Load(hiree)).DailyUsed);
    }

    [Fact]
    public async Task MercenaryCleared_OnDailyReset()
    {
        await SeedAsync("wx1", tokens: 1);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        var flags = PlayerFlagsHelper.Load(p);
        var c = ConquestTokenStateHelper.Load(flags);
        c.DailyResetKey = "2020-01-01";
        c.MercenaryAvailable = 5;
        PlayerFlagsHelper.Save(p, flags);
        await _db.SaveChangesAsync();
        _ = await _conquest.ShowHomeAsync("wx1");
        p = await _db.Players.FirstAsync(x => x.WxId == "wx1");
        Assert.Equal(0, ConquestTokenStateHelper.Load(PlayerFlagsHelper.Load(p)).MercenaryAvailable);
    }

    [Fact]
    public async Task GmUnlimited_CancelRestoresLimits()
    {
        await SeedGmAsync("gm2", tokens: 0);
        await _gm.AdjustDailyAsync("gm2", "gm2", "无限", 0, CancellationToken.None);
        Assert.True((await _conquest.SweepAsync("gm2", 1)).Ok);
        await _gm.AdjustDailyAsync("gm2", "gm2", "取消无限", 0, CancellationToken.None);
        var (ok, _) = await _conquest.SweepAsync("gm2", 1);
        Assert.False(ok);
    }

    [Fact]
    public async Task Sweep1_ConsumesOneTokenAndOneDaily()
    {
        await SeedAsync("wx2", tokens: 2);
        Assert.True((await _conquest.SweepAsync("wx2", 1)).Ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "wx2");
        Assert.Equal(1, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "zhengfaling"));
        Assert.Equal(1, ConquestTokenStateHelper.Load(PlayerFlagsHelper.Load(p)).DailyUsed);
    }

    [Fact]
    public async Task GmUnlimited_BypassesTokenAndDaily()
    {
        await SeedGmAsync("gm1", tokens: 0);
        await _gm.AdjustDailyAsync("gm1", "gm1", "无限", 0, CancellationToken.None);
        Assert.True((await _conquest.SweepAsync("gm1", 5)).Ok);
        var p = await _db.Players.FirstAsync(x => x.WxId == "gm1");
        Assert.Equal(0, InventoryHelper.Get(InventoryHelper.Parse(p.InventoryJson), "zhengfaling"));
    }

    [Fact]
    public async Task ExpeditionService_Unaffected()
    {
        await SeedAsync("wx1", tokens: 0);
        var exp = new ExpeditionService(_db, _config, null!);
        var menu = await exp.ShowExpeditionAsync("wx1");
        Assert.Contains("征伐挑战", menu);
    }

    private async Task SeedAsync(string wxId, int tokens = 0, long tianjing = 0, bool gm = false)
    {
        if (await _db.Players.AnyAsync(x => x.WxId == wxId))
            return;
        var inv = new Dictionary<string, int>();
        if (tokens > 0) inv["zhengfaling"] = tokens;
        _db.Players.Add(new PlayerEntity
        {
            WxId = wxId,
            NickName = wxId,
            Level = 100,
            TianJing = tianjing,
            InventoryJson = InventoryHelper.Serialize(inv),
            PlayerFlagsJson = gm ? "{\"isGm\":true}" : "{}",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync();
    }

    private async Task SeedGmAsync(string wxId, int tokens = 0)
    {
        await SeedAsync(wxId, tokens, gm: true);
        var p = await _db.Players.FirstAsync(x => x.WxId == wxId);
        PlayerFlagsHelper.SetGm(p, true);
        await _db.SaveChangesAsync();
    }
}
