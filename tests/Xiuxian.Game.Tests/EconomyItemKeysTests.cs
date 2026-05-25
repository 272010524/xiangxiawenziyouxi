using Xunit;
using Xiuxian.Game.Core.Economy;

namespace Xiuxian.Game.Tests;

public sealed class EconomyItemKeysTests
{
    [Theory]
    [InlineData("wunian_fu", "wunianfu")]
    [InlineData("panshiling", "pan_chumen")]
    [InlineData("tongbao_ruyi", "tongbao_ruyi")]
    public void Normalize_MapsLegacyKeys(string input, string expected) =>
        Assert.Equal(expected, EconomyItemKeys.Normalize(input));
}
