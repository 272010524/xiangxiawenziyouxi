using System.Text.Json;
using Xiuxian.Tools.Doctor;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class RunRingBoxConfigValidationTests
{
    private static readonly HashSet<string> Items = new(StringComparer.OrdinalIgnoreCase)
    {
        "qiankun_box", "hongmeng_box", "hongmeng_xianqi", "lingcao", "xinfa_canjuan"
    };

    [Fact]
    public void Doctor_RejectsMissingHongmengXianqiItem()
    {
        var root = MinimalBoxesRoot();
        var report = new DoctorReport("test");
        var known = new HashSet<string>(Items, StringComparer.OrdinalIgnoreCase);
        known.Remove("hongmeng_xianqi");
        RunRingBoxConfigValidation.Validate(root, "run_ring_boxes.json", report, known);
        Assert.True(report.HasErrors);
    }

    [Fact]
    public void Doctor_RejectsOverlappingExpTiers()
    {
        var root = JsonDocument.Parse("""
            {
              "status":"active",
              "boxes":[{"boxKey":"hongmeng_box","weeklyOpenLimit":10,"guaranteeEvery":5,"guaranteeItemKey":"hongmeng_xianqi"}],
              "pools":[{"poolKey":"hongmeng_box_basic","entries":[{"rewardType":"item","itemKey":"lingcao","weight":1,"minCount":1,"maxCount":1}]}],
              "hongmengXianqi":{"itemKey":"hongmeng_xianqi","dailyUseLimit":1,
                "expPercentByLevel":[
                  {"minLevel":1,"maxLevel":200,"percent":1},
                  {"minLevel":150,"maxLevel":300,"percent":0.5}
                ]}
            }
            """).RootElement;
        var report = new DoctorReport("test");
        RunRingBoxConfigValidation.Validate(root, "run_ring_boxes.json", report, Items);
        Assert.True(report.HasErrors);
    }

    [Fact]
    public void Doctor_RejectsForbiddenSkillBookType()
    {
        var root = JsonDocument.Parse("""
            {
              "status":"active",
              "boxes":[{"boxKey":"qiankun_box","rewardPoolKey":"qiankun_box_basic"}],
              "pools":[{"poolKey":"qiankun_box_basic","entries":[{"rewardType":"divine_skill_book","itemKey":"x","weight":1,"minCount":1,"maxCount":1}]}],
              "hongmengXianqi":{"itemKey":"hongmeng_xianqi","dailyUseLimit":1,"expPercentByLevel":[{"minLevel":1,"maxLevel":999,"percent":1}]}
            }
            """).RootElement;
        var report = new DoctorReport("test");
        RunRingBoxConfigValidation.Validate(root, "run_ring_boxes.json", report, Items);
        Assert.True(report.HasErrors);
    }

    private static JsonElement MinimalBoxesRoot() =>
        JsonDocument.Parse("""
            {
              "status":"active",
              "boxes":[
                {"boxKey":"qiankun_box","rewardPoolKey":"qiankun_box_basic"},
                {"boxKey":"hongmeng_box","weeklyOpenLimit":10,"guaranteeEvery":5,"guaranteeItemKey":"hongmeng_xianqi","rewardPoolKey":"hongmeng_box_basic"}
              ],
              "pools":[
                {"poolKey":"qiankun_box_basic","entries":[{"rewardType":"item","itemKey":"lingcao","weight":1,"minCount":1,"maxCount":1}]},
                {"poolKey":"hongmeng_box_basic","entries":[{"rewardType":"item","itemKey":"lingcao","weight":1,"minCount":1,"maxCount":1}]}
              ],
              "hongmengXianqi":{"itemKey":"hongmeng_xianqi","dailyUseLimit":1,
                "expPercentByLevel":[{"minLevel":1,"maxLevel":999,"percent":1}]}
            }
            """).RootElement;
}
