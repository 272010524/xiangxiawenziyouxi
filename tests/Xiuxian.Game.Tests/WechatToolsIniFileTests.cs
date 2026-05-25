using Xiuxian.Infrastructure.Hosting;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class WechatToolsIniFileTests
{
    [Fact]
    public void Read_ParseKeyValuePairs()
    {
        var path = Path.Combine(Path.GetTempPath(), $"wt-{Guid.NewGuid():N}.ini");
        try
        {
            File.WriteAllText(path, """
                [config]
                RecvMessageMode = http
                TcpOpen = 0
                """);
            var dict = WechatToolsIniFile.Read(path);
            Assert.Equal("http", dict["RecvMessageMode"]);
            Assert.Equal("0", dict["TcpOpen"]);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
