using System.Text.Json;
using Xunit;

namespace Xiuxian.Game.Tests;

/// <summary>确保 economy.json 中可消耗效果均有实现分支（材料类除外）。</summary>
public sealed class EconomyEffectsCoverageTests
{
    private static readonly HashSet<string> MaterialOnlyTypes = ["divineRefine", "treasureOrigin"];

    private static readonly HashSet<string> ImplementedTypes =
    [
        "randomCrystal", "randomTianJing", "hireMercenary", "currencyBoost",
        "treasureChest", "clearMind", "breakBond", "sectLeave"
    ];

    [Fact]
    public void Economy_Effects_AllConsumableTypes_AreImplemented()
    {
        var path = Path.Combine(RepoPaths.FindGameConfigDir(), "economy.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var effects = doc.RootElement.GetProperty("effects");
        foreach (var prop in effects.EnumerateObject())
        {
            var type = prop.Value.GetProperty("type").GetString() ?? "";
            if (MaterialOnlyTypes.Contains(type)) continue;
            Assert.True(ImplementedTypes.Contains(type),
                $"economy.json 效果 [{prop.Name}] type={type} 需在 GameplayExtensionService 实现");
        }
    }
}
