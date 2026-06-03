using System.Text.Json;
using Xiuxian.Tools.Doctor;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class ConquestBeastConfigValidationTests
{
    [Fact]
    public void Doctor_RejectsMissingItemKey()
    {
        var root = JsonDocument.Parse("""
            {"status":"active","battle":{"durationSeconds":180,"maxRounds":30},
            "beastScaling":{"tokenLevelMultiplierPerLevel":0.03,"basePowerRatio":0.88},
            "rewards":{"poolKey":"conquest_beast_basic"},
            "pools":[{"poolKey":"conquest_beast_basic","entries":[{"itemKey":"not_a_real_item_xyz","weight":1,"minCount":1,"maxCount":1}]}]}
            """).RootElement;
        var report = new DoctorReport("test");
        var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "lingcao" };
        ConquestBeastConfigValidation.Validate(root, "conquest_beast_rules.json", report, known);
        Assert.True(report.HasErrors);
    }

    [Fact]
    public void Doctor_RejectsAncestorStyleReward()
    {
        var root = JsonDocument.Parse("""
            {"status":"active","battle":{"durationSeconds":180,"maxRounds":30},
            "beastScaling":{"tokenLevelMultiplierPerLevel":0.03,"basePowerRatio":0.88},
            "rewards":{"poolKey":"p1"},
            "pools":[{"poolKey":"p1","entries":[{"itemKey":"xianqi_benyuan","weight":1,"minCount":1,"maxCount":1}]}]}
            """).RootElement;
        var report = new DoctorReport("test");
        var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "xianqi_benyuan" };
        ConquestBeastConfigValidation.Validate(root, "conquest_beast_rules.json", report, known);
        Assert.True(report.HasErrors);
    }
}
