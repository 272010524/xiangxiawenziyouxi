using Microsoft.Extensions.Logging.Abstractions;
using Xiuxian.Game.Content;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class SpiritualRootConfigValidationTests
{
    [Fact]
    public void ConfigFiles_ExistAndActive()
    {
        var root = RepoPaths.FindGameConfigDir();
        foreach (var f in new[]
                 {
                     "spiritual_roots.json", "spiritual_root_skills.json", "spiritual_root_restraints.json",
                     "spiritual_skill_progression.json", "spiritual_skill_costs.json"
                 })
        {
            var text = File.ReadAllText(Path.Combine(root, f));
            Assert.Contains("\"active\"", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task GameConfigStore_LoadsSpiritualRootGameplay()
    {
        var config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await config.LoadAsync();
        Assert.True(config.IsSpiritualRootGameplayActive);
        Assert.Equal(10, config.SpiritualRootsGameplay.Roots.Count);
        Assert.Equal(15, config.SpiritualRootSkills.Skills.Count);
        Assert.Equal(10, config.SpiritualSkillProgression.Proficiency.MaxLevel);
        Assert.Equal(500, config.SpiritualSkillCosts.SpiritPowerCost.ElementBaseSkill);
    }

    [Fact]
    public async Task Progression_ExpByLevel_MatchesCustomerSpec()
    {
        var config = new GameConfigStore(new DataPaths(RepoPaths.FindRepoRoot()), NullLogger<GameConfigStore>.Instance);
        await config.LoadAsync();
        var exp = config.SpiritualSkillProgression.Proficiency.ExpByLevel;
        Assert.Equal(10, exp.Count);
        for (var i = 0; i < 10; i++)
            Assert.Equal((i + 1) * 20000, exp[i]);
    }
}
