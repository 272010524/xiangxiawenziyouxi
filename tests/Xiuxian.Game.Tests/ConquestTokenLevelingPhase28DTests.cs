using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Abstractions.Conquest;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Conquest;
using Xiuxian.Game.Core.Inventory;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class ConquestTokenLevelingPhase28DTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private XiuxianDbContext _db = null!;
    private GameConfigStore _config = null!;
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
        Assert.True(_config.IsConquestTokenLevelingActive);
        var beast = new ConquestBeastService(_db, _config);
        var partStore = new ConquestBeastParticipationStore();
        var participation = new ConquestBeastParticipationService(_db, _config, partStore);
        _conquest = new ConquestTokenService(_db, _config, beast, participation, NullLogger<ConquestTokenService>.Instance);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(30, 2)]
    [InlineData(31, 4)]
    [InlineData(91, 20)]
    [InlineData(361, 800)]
    public void UsesPerLevel_MatchesCustomerTable(int playerLevel, int expected)
    {
        var need = ConquestTokenLevelingHelper.UsesPerLevel(playerLevel, _config.ConquestTokenLeveling);
        Assert.Equal(expected, need);
    }

    [Fact]
    public void ApplyActionUses_TwoOpensAtLevel1_RaisesTokenLevel()
    {
        var state = new ConquestTokenState();
        var r1 = ConquestTokenLevelingHelper.ApplyActionUses(state, 1, 1, _config.ConquestTokenLeveling);
        Assert.Equal(0, r1.LevelsGained);
        Assert.Equal(1, state.UsesTowardNextLevel);
        var r2 = ConquestTokenLevelingHelper.ApplyActionUses(state, 1, 1, _config.ConquestTokenLeveling);
        Assert.Equal(1, r2.LevelsGained);
        Assert.Equal(2, state.TokenLevel);
        Assert.Equal(0, state.UsesTowardNextLevel);
    }

    [Fact]
    public async Task Home_ShowsTokenLevelProgress()
    {
        await SeedAsync("wx28d", level: 10, tokens: 5);
        var text = await _conquest.ShowHomeAsync("wx28d");
        Assert.Contains("征伐令等级", text);
        Assert.Contains("0/2", text);
    }

    [Fact]
    public async Task OpenTwice_LevelsUp_AndReplyMentionsUpgrade()
    {
        await SeedAsync("wx28d2", level: 1, tokens: 5);
        await _conquest.OpenAsync("wx28d2");
        var (_, reply) = await _conquest.OpenAsync("wx28d2");
        Assert.Contains("升至", reply);
        var c = ConquestTokenStateHelper.Load(PlayerFlagsHelper.Load(await _db.Players.FirstAsync(x => x.WxId == "wx28d2")));
        Assert.Equal(2, c.TokenLevel);
    }

    private async Task SeedAsync(string wxId, int level = 1, int tokens = 10, long tianjing = 0)
    {
        if (await _db.Players.AnyAsync(x => x.WxId == wxId)) return;
        var inv = new Dictionary<string, int>();
        if (tokens > 0) inv["zhengfaling"] = tokens;
        _db.Players.Add(new PlayerEntity
        {
            WxId = wxId,
            NickName = wxId,
            Level = level,
            TianJing = tianjing,
            InventoryJson = InventoryHelper.Serialize(inv),
            PlayerFlagsJson = "{}",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await _db.SaveChangesAsync();
    }
}
