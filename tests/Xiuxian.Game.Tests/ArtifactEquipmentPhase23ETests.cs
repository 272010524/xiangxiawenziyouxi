using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Content;
using Xiuxian.Game.Core.Equipment;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class ArtifactEquipmentPhase23ETests : IAsyncLifetime
{
    private GameConfigStore _config = null!;

    public async Task InitializeAsync()
    {
        _config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await _config.LoadAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public void ArtifactForgeAndGrowth_ConfigsActive()
    {
        Assert.True(_config.IsArtifactForgeActive);
        Assert.True(_config.IsArtifactGrowthActive);
    }

    [Fact]
    public void GenerateArtifact_IsArtifactWithSetName()
    {
        var entry = ArtifactGenerator.Generate(_config, "91", "weapon", "baojun");
        Assert.True(entry.IsArtifact);
        Assert.Contains("暴君", entry.Name);
        Assert.False(string.IsNullOrEmpty(entry.Grade));
    }

    [Fact]
    public void GrowthBonuses_ScalesWithLevel()
    {
        var e = new EquipEntry { Slot = "weapon", GrowthLevel = 3, IsArtifact = true };
        var (atk, _, _) = ArtifactGrowthHelper.GrowthBonuses(e, _config);
        Assert.Equal(600 * 3, atk);
    }
}
