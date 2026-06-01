using Xiuxian.Game.Content.Admin;
using Xiuxian.Infrastructure.Paths;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class GameConfigTypeRegistryTests
{
    [Fact]
    public void AllGameJsonFiles_HaveChineseVisualType()
    {
        var gameDir = Path.Combine(RepoPaths.FindRepoRoot(), "data", "assets", "game");
        var files = Directory.GetFiles(gameDir, "*.json").Select(Path.GetFileName).Cast<string>().ToList();
        var missing = new List<string>();
        foreach (var f in files)
        {
            if (!GameConfigTypeRegistry.TryGet(f, out var dn, out var t) || t == typeof(object))
                missing.Add(f);
            else
                Assert.DoesNotMatch(@"\.json$", dn);
                Assert.False(dn.Contains('_'), $"显示名不应含下划线：{dn} ({f})");
        }
        Assert.True(missing.Count == 0, "未注册可视化：" + string.Join(", ", missing));
    }
}