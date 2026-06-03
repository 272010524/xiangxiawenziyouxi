using System.Text.Json;
using Xiuxian.Infrastructure.Paths;
using Xiuxian.Tools.Doctor;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class RunRingTaskQuotaConfigValidationTests
{
    [Fact]
    public void Active_Config_Passes_Doctor_Validation()
    {
        var path = Path.Combine(RepoPaths.FindGameConfigDir(), "run_ring_task_quotas.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var report = new DoctorReport("test");
        RunRingTaskQuotaConfigValidation.Validate(doc.RootElement, path, report, new HashSet<string>());
        Assert.False(report.HasErrors);
    }

    [Fact]
    public void Doctor_Catches_Duplicate_Category()
    {
        var json = """{"status":"active","ringsPerPlan":100,"requiredCategoriesPer100Rings":["explore_once","explore_once"]}""";
        using var doc = JsonDocument.Parse(json);
        var report = new DoctorReport("test");
        RunRingTaskQuotaConfigValidation.Validate(doc.RootElement, "run_ring_task_quotas.json", report, new HashSet<string>());
        Assert.True(report.HasErrors);
    }

    [Fact]
    public void Doctor_Catches_Mandatory_Min_Sum_Over_100()
    {
        var limits = string.Join(',', Enumerable.Range(0, 30).Select(i => "\"c" + i + "\":{\"min\":4,\"max\":5}"));
        var json = "{\"status\":\"active\",\"ringsPerPlan\":100,\"per100RingLimits\":{" + limits + "}}";
        using var doc = JsonDocument.Parse(json);
        var report = new DoctorReport("test");
        RunRingTaskQuotaConfigValidation.Validate(doc.RootElement, "run_ring_task_quotas.json", report, new HashSet<string>());
        Assert.True(report.HasErrors);
    }

    [Fact]
    public void Doctor_Catches_Unknown_Category()
    {
        var json = """{"status":"active","ringsPerPlan":100,"per100RingLimits":{"not_a_real_category_xyz":{"min":1,"max":2}}}""";
        using var doc = JsonDocument.Parse(json);
        var report = new DoctorReport("test");
        RunRingTaskQuotaConfigValidation.Validate(doc.RootElement, "run_ring_task_quotas.json", report, new HashSet<string>());
        Assert.True(report.HasErrors);
    }

    [Fact]
    public void Doctor_Catches_Equipment_Max_Over_5()
    {
        var json = """{"status":"active","ringsPerPlan":100,"equipmentTaskRules":{"maxPer100Rings":6}}""";
        using var doc = JsonDocument.Parse(json);
        var report = new DoctorReport("test");
        RunRingTaskQuotaConfigValidation.Validate(doc.RootElement, "run_ring_task_quotas.json", report, new HashSet<string>());
        Assert.True(report.HasErrors);
    }

}
