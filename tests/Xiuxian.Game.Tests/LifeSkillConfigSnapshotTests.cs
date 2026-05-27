using System.Text.Json;
using Xiuxian.Game.Content.Models;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class LifeSkillConfigSnapshotTests
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    [Fact]
    public void HerbAreas_ConfigMatchesCurrentPublishedStructure()
    {
        var cfg = Load<GatheringAreasFile>("herb_areas.json");

        Assert.Equal(7, cfg.Areas.Count);
        Assert.Equal(45, cfg.Areas.SelectMany(x => x.Drops).Count());
        Assert.Equal("灵草仙居|天澜草原|丹霞洞|药王峰|蓬莱秘境|洞天秘园|瑶池仙宫",
            string.Join("|", cfg.Areas.OrderBy(x => x.Id).Select(x => x.Name)));
        Assert.Equal(Enumerable.Range(1, 45), cfg.Areas.SelectMany(x => x.Drops).OrderBy(x => x.No).Select(x => x.No));
        Assert.Contains(cfg.Areas.Single(x => x.Id == 6).Drops, x => x.Item == "jiuxiao_jiangxue");
    }

    [Fact]
    public void MiningAreas_ConfigMatchesCurrentPublishedStructure()
    {
        var cfg = Load<GatheringAreasFile>("mining_areas.json");

        Assert.Equal(6, cfg.Areas.Count);
        Assert.Equal(30, cfg.Areas.SelectMany(x => x.Drops).Count());
        Assert.Equal("毒蛇山脉|星铁矿区|暗窟灵脉|灵晶宝山|陨石深渊|星际矿区",
            string.Join("|", cfg.Areas.OrderBy(x => x.Id).Select(x => x.Name)));
        Assert.Equal(Enumerable.Range(1, 30), cfg.Areas.SelectMany(x => x.Drops).OrderBy(x => x.No).Select(x => x.No));
        Assert.Contains(cfg.Areas.Single(x => x.Id == 6).Drops, x => x.DisplayName == "元素晶矿" && x.EquipLevels == "法宝");
    }

    [Fact]
    public void AlchemyRecipes_ConfigSupportsTenPagesAndFortyRecipes()
    {
        var life = Load<LifeSkillsConfigFile>("life_skills.json");
        var alchemy = Load<AlchemyRecipesFile>("alchemy_recipes.json");

        Assert.Equal(40, alchemy.Recipes.Count);
        Assert.Equal(10, life.MaxAlchemyBagPage);
        Assert.Equal(4, life.AlchemyBagPageSize);
        Assert.Equal(40, life.MaxAlchemyBagPage * life.AlchemyBagPageSize);
        Assert.Contains(alchemy.Recipes, x => x.Id == 40 && x.Name == "混沌开天丹" && x.MaxSuccessPercent == 40);
    }

    [Fact]
    public void TextTemplates_ConfigContainsUnifiedErrorPrefix()
    {
        var text = Load<TextTemplatesConfigFile>("text_templates.json");

        Assert.Equal("❌", text.ErrorPrefix);
        Assert.True(text.Errors.ContainsKey("areaNotFound"));
        Assert.True(text.Common.ContainsKey("alchemyBagFooter"));
    }

    private static T Load<T>(string fileName)
    {
        var path = Path.Combine(RepoPaths.FindGameConfigDir(), fileName);
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<T>(json, JsonOptions)
               ?? throw new InvalidOperationException($"Cannot deserialize {fileName}");
    }
}
