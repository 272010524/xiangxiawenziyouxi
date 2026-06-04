using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Kunlun;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class KunlunCultivationRoomTests : IAsyncLifetime
{
    private GameConfigStore _config = null!;

    public async Task InitializeAsync()
    {
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public void CultivationRoom_ConfigActive()
    {
        Assert.True(_config.IsKunlunCultivationRoomActive);
        Assert.Equal(1_200_000, _config.KunlunCultivationRoom.BaseCultivationPerHour);
        Assert.Equal(1.0, _config.KunlunCultivationRoom.DualCultivationMultiplier);
    }

    [Fact]
    public void Settle_UsesBase1_2M_AndCaveBonus()
    {
        var p = new PlayerEntity { WxId = "t", Level = 200, CaveLevel = 10, SpiritArrayLevel = 5 };
        var room = new KunlunCultivationRoomState { PlannedHours = 2, UsedDelayToken = false };
        var settle = KunlunCultivationRoomCalculator.Settle(
            p, null, room, _config.KunlunCultivationRoom, _config, TimeSpan.FromHours(2), veinBonusPct: 2, charmMul: 1.0);
        Assert.Equal(2, settle.BillableHours);
        Assert.True(settle.Cultivation >= 2_400_000);
    }

    [Fact]
    public void Dual_UsesHigherCaveLevel()
    {
        var p = new PlayerEntity { WxId = "a", CaveLevel = 3, SpiritArrayLevel = 1 };
        var mate = new PlayerEntity { WxId = "b", CaveLevel = 20, SpiritArrayLevel = 8 };
        var (cave, array) = KunlunCultivationRoomCalculator.ResolveEffectiveCaveLevels(
            p, mate, _config.KunlunCultivationRoom);
        Assert.Equal(20, cave);
        Assert.Equal(8, array);
    }
}
