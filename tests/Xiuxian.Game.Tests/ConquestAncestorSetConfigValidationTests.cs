using System.Text.Json;
using Xiuxian.Infrastructure.Paths;
using Xiuxian.Tools.Doctor;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class ConquestAncestorSetConfigValidationTests
{
    [Fact]
    public void Active_Config_Passes()
    {
        var path = Path.Combine(RepoPaths.FindGameConfigDir(), "conquest_ancestor_set_rules.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var report = new DoctorReport("test");
        ConquestAncestorSetConfigValidation.Validate(doc.RootElement, path, report);
        Assert.False(report.HasErrors);
    }

    [Fact]
    public void Doctor_Catches_Duplicate_Name()
    {
        var json = """
            {"status":"active","source":"conquest_beast","set":{"setKey":"ancestor_set","parts":["武器","衣服","帽子","腰带","手镯","鞋子"]},"namePools":{"武器":["重复","重复"],"衣服":["衣"],"帽子":["帽"],"腰带":["带"],"手镯":["镯"],"鞋子":["鞋"]},"drop":{"baseChance":0.01,"pityEvery":100}}
            """;
        using var doc = JsonDocument.Parse(json);
        var report = new DoctorReport("test");
        ConquestAncestorSetConfigValidation.Validate(doc.RootElement, "conquest_ancestor_set_rules.json", report);
        Assert.True(report.HasErrors);
    }

    [Fact]
    public void Doctor_Catches_Missing_Part()
    {
        var json = """
            {"status":"active","source":"conquest_beast","set":{"setKey":"ancestor_set","parts":["武器"]},"namePools":{"武器":["刀"]},"drop":{"baseChance":0.01,"pityEvery":0}}
            """;
        using var doc = JsonDocument.Parse(json);
        var report = new DoctorReport("test");
        ConquestAncestorSetConfigValidation.Validate(doc.RootElement, "conquest_ancestor_set_rules.json", report);
        Assert.True(report.HasErrors);
    }

    [Fact]
    public void Doctor_Catches_Invalid_BaseChance()
    {
        var json = """
            {"status":"active","source":"conquest_beast","set":{"setKey":"ancestor_set","parts":["武器","衣服","帽子","腰带","手镯","鞋子"]},"namePools":{"武器":["刀"],"衣服":["衣"],"帽子":["帽"],"腰带":["带"],"手镯":["镯"],"鞋子":["鞋"]},"drop":{"baseChance":2,"pityEvery":0}}
            """;
        using var doc = JsonDocument.Parse(json);
        var report = new DoctorReport("test");
        ConquestAncestorSetConfigValidation.Validate(doc.RootElement, "conquest_ancestor_set_rules.json", report);
        Assert.True(report.HasErrors);
    }
}
