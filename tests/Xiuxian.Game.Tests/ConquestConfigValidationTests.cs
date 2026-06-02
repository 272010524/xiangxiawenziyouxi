using System.Text.Json;
using Xiuxian.Tools.Doctor;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class ConquestConfigValidationTests
{
    [Fact]
    public void Doctor_RejectsBadDailyLimit()
    {
        var root = JsonDocument.Parse("""
            {"status":"active","tokenItemKey":"zhengfaling","mercenaryItemKey":"guyongling",
            "tianjingPrice":1200,"dailyLimit":299,"resetHour":0,"sweepCostToken":1,"maxBatchSweep":100,
            "baseRewardPoolKey":"conquest_sweep_basic"}
            """).RootElement;
        var report = new DoctorReport("test");
        ConquestConfigValidation.Validate(root, "conquest_token_rules.json", report, null);
        Assert.True(report.HasErrors);
    }
}
