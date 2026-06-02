using Xunit;
using Xiuxian.Infrastructure.Configuration;
using Xiuxian.Infrastructure.Hosting;

namespace Xiuxian.Game.Tests;

public sealed class HookInjectRefreshPolicyTests
{
    [Fact]
    public void ShouldRefreshInject_WhenAutoRefreshInjectTrue()
    {
        var opts = new HookOptions { AutoRefreshInject = true, AutoStartInject = false };
        Assert.True(HookInjectRefreshPolicy.ShouldRefreshInject(opts));
    }

    [Fact]
    public void ShouldRefreshInject_WhenAutoStartInjectTrue()
    {
        var opts = new HookOptions { AutoRefreshInject = false, AutoStartInject = true };
        Assert.True(HookInjectRefreshPolicy.ShouldRefreshInject(opts));
    }

    [Fact]
    public void ShouldNotRefreshInject_WhenBothFalse()
    {
        var opts = new HookOptions { AutoRefreshInject = false, AutoStartInject = false };
        Assert.False(HookInjectRefreshPolicy.ShouldRefreshInject(opts));
    }
}
