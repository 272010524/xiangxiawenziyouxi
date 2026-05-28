using System.Text.Json;
using System.Text.RegularExpressions;
using Xunit;

namespace Xiuxian.Game.Tests;

public sealed class CommandRegistryConsistencyTests
{
    [Fact]
    public void CommandsJson_ContainsAllRegisteredHandlerNames()
    {
        var repo = RepoPaths.FindRepoRoot();
        var extPath = Path.Combine(repo, "src", "Xiuxian.Game.Commands", "Modules", "CommandRegistrationModules.cs");
        var handlersDir = Path.Combine(repo, "src", "Xiuxian.Game.Commands", "Handlers");
        var typeRe = new Regex(@"Register<(\w+Handler)>", RegexOptions.Compiled);
        var nameRe = new Regex(@"public\s+(?:override\s+)?string\s+Name\s*=>\s*""([^""]+)""", RegexOptions.Compiled);
        var ctorNameRe = new Regex(@":\s*\w+\([^)]*,\s*""[^""]*"",\s*""([^""]+)""\)", RegexOptions.Compiled);
        var expectedNames = new List<string>();
        foreach (Match tm in typeRe.Matches(File.ReadAllText(extPath)))
        {
            var typeName = tm.Groups[1].Value;
            var file = FindHandlerFile(handlersDir, typeName);
            Assert.NotNull(file);
            var block = ExtractHandlerBlock(File.ReadAllText(file!), typeName);
            Assert.NotNull(block);
            var nm = nameRe.Match(block).Success
                ? nameRe.Match(block).Groups[1].Value
                : ctorNameRe.Match(block).Groups[1].Value;
            expectedNames.Add(nm);
        }

        var jsonPath = Path.Combine(RepoPaths.FindGameConfigDir(), "commands.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(jsonPath));
        var registered = doc.RootElement.GetProperty("commands").EnumerateArray()
            .Select(e => e.GetProperty("name").GetString()!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var missing = expectedNames.Where(n => !registered.Contains(n)).ToList();
        Assert.Empty(missing);
    }

    [Fact]
    public void CommandsJson_Aliases_MatchHandlerWhenPresent()
    {
        var repo = RepoPaths.FindRepoRoot();
        var handlersDir = Path.Combine(repo, "src", "Xiuxian.Game.Commands", "Handlers");
        var aliasesRe = new Regex(@"public\s+IEnumerable<string>\s+Aliases\s*=>\s*(.+?);", RegexOptions.Singleline);
        var registerRe = new Regex(@"Register<(\w+Handler)>", RegexOptions.Compiled);
        var extPath = Path.Combine(repo, "src", "Xiuxian.Game.Commands", "Modules", "CommandRegistrationModules.cs");
        var jsonPath = Path.Combine(RepoPaths.FindGameConfigDir(), "commands.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(jsonPath));
        var byHandler = doc.RootElement.GetProperty("commands").EnumerateArray()
            .ToDictionary(
                e => e.GetProperty("handler").GetString()!,
                e => e,
                StringComparer.Ordinal);

        foreach (Match tm in registerRe.Matches(File.ReadAllText(extPath)))
        {
            var typeName = tm.Groups[1].Value;
            var handlerKey = typeName.EndsWith("Handler", StringComparison.Ordinal) ? typeName[..^7] : typeName;
            var file = FindHandlerFile(handlersDir, typeName);
            Assert.NotNull(file);
            var block = ExtractHandlerBlock(File.ReadAllText(file!), typeName);
            Assert.NotNull(block);
            var am = aliasesRe.Match(block);
            if (!am.Success) continue;
            Assert.True(byHandler.ContainsKey(handlerKey));
            var jsonAliases = byHandler[handlerKey].TryGetProperty("aliases", out var arr)
                ? arr.EnumerateArray().Select(x => x.GetString()!).ToList()
                : [];
            foreach (Match m in Regex.Matches(am.Groups[1].Value, @"""([^""]+)"""))
                Assert.Contains(m.Groups[1].Value, jsonAliases);
        }
    }

    private static string? FindHandlerFile(string handlersDir, string typeName)
    {
        foreach (var file in Directory.GetFiles(handlersDir, "*.cs", SearchOption.AllDirectories))
        {
            var text = File.ReadAllText(file);
            if (text.Contains($"class {typeName}", StringComparison.Ordinal))
                return file;
        }
        return null;
    }

    private static string? ExtractHandlerBlock(string fileText, string typeName)
    {
        var marker = $"class {typeName}";
        var start = fileText.IndexOf(marker, StringComparison.Ordinal);
        if (start < 0) return null;
        var slice = fileText[start..];
        var classRe = new Regex(@"(?:public\s+)?(?:sealed\s+)?class\s+(\w+Handler)\b", RegexOptions.Compiled);
        var matches = classRe.Matches(slice);
        return matches.Count <= 1 ? slice : slice[..matches[1].Index];
    }

    [Fact]
    public void CommandsJson_Count_MatchesDiRegistration()
    {
        var extPath = Path.Combine(RepoPaths.FindRepoRoot(), "src", "Xiuxian.Game.Commands", "Modules", "CommandRegistrationModules.cs");
        var registerCount = Regex.Matches(File.ReadAllText(extPath), @"Register<\w+Handler>").Count;
        var jsonPath = Path.Combine(RepoPaths.FindGameConfigDir(), "commands.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(jsonPath));
        var cmdCount = doc.RootElement.GetProperty("commands").GetArrayLength();
        Assert.Equal(registerCount, cmdCount);
    }

}
