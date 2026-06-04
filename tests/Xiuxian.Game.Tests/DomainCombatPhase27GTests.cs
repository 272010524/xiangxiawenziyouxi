using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Constitution;
using Xiuxian.Game.Core.Domain;
using Xiuxian.Game.Core.DaoFruit;
using Xiuxian.Game.Core.Players;
using Xiuxian.Infrastructure.Data.Entities;
using Xiuxian.Infrastructure.Paths;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class DomainCombatPhase27GTests : IAsyncLifetime
{
    private GameConfigStore _config = null!;

    public async Task InitializeAsync()
    {
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public void DomainEffects_ConfigActive()
    {
        Assert.Equal("active", _config.DomainEffects.Status, ignoreCase: true);
        Assert.True(_config.DomainEffects.Effects.Count >= 13);
        Assert.True(_config.IsKunlunHeartMethodActive);
    }

    [Fact]
    public void KunlunHeart_SumBonuses_ScalesWithLevel()
    {
        var p = new PlayerEntity { WxId = "k", PlayerFlagsJson = "{}" };
        var flags = PlayerFlagsHelper.Load(p);
        flags.KunlunHeartMethods = new KunlunExtendedHeartMethodState();
        flags.KunlunHeartMethods.Levels["yuan_chu_wu_shang"] = 50;
        PlayerFlagsHelper.Save(p, flags);
        var (hp, atk, def, soul, _) = KunlunHeartMethodService.SumBonuses(p, _config);
        Assert.True(hp > 0 && atk > 0 && soul > 0);
    }

    [Fact]
    public void DaoFruit_SoulCap_Persists()
    {
        var p = new PlayerEntity { WxId = "t", PlayerFlagsJson = "{}" };
        DaoFruitRewardHelper.GrantSoulCap(p, 100);
        Assert.Equal(100, DaoFruitRewardHelper.GetSoulCapBonus(p));
    }

}
