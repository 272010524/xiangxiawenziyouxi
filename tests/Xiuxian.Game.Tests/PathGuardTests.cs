using Xunit;
using Xiuxian.Infrastructure.Paths;

namespace Xiuxian.Game.Tests;

public sealed class PathGuardTests
{
    [Fact]
    public void TryResolveUnder_ValidRelative_ReturnsTrue()
    {
        var root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "xiuxian-pg-" + Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(root);
        try
        {
            var ok = PathGuard.TryResolveUnder(root, "game/items.json", out var full, out var err);
            Assert.True(ok, err);
            Assert.StartsWith(root, full, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public void TryResolveUnder_Traversal_Rejects()
    {
        var root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "xiuxian-pg-" + Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(root);
        try
        {
            var ok = PathGuard.TryResolveUnder(root, "..\\outside.txt", out _, out var err);
            Assert.False(ok);
            Assert.NotNull(err);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}
