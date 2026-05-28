using System.Text.RegularExpressions;
using Xiuxian.Game.Abstractions.Pipeline;
using Xiuxian.WeChat.Pipeline;
using Xunit;

namespace Xiuxian.Game.Tests.Governance;

public sealed class DoctorAndDiagnosticsTests
{
    [Fact]
    public void HookPipelineDiagnostics_ShouldKeepRingBufferCapacity()
    {
        var diagnostics = new HookPipelineDiagnostics(10);
        for (var i = 0; i < 35; i++)
        {
            diagnostics.Record(new HookPipelineEvent(
                DateTimeOffset.UtcNow,
                "inbound",
                "in",
                "received",
                "test",
                $"evt-{i}"));
        }

        var snapshot = diagnostics.Snapshot();
        Assert.Equal(10, snapshot.Count);
        Assert.Equal(35, snapshot.TotalReceived);
    }

    [Fact]
    public void CommandRegistration_ShouldCoverAllHandlerTypes()
    {
        var repoRoot = FindRepoRoot();
        var commandsRoot = Path.Combine(repoRoot, "src", "Xiuxian.Game.Commands");
        var moduleFile = Path.Combine(commandsRoot, "Modules", "CommandRegistrationModules.cs");
        var moduleText = File.ReadAllText(moduleFile);
        var registered = Regex.Matches(moduleText, @"Register<([A-Za-z_]\w+Handler)>")
            .Select(m => m.Groups[1].Value)
            .ToHashSet(StringComparer.Ordinal);

        var allHandlers = Directory.EnumerateFiles(commandsRoot, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains(@"\bin\") && !f.Contains(@"\obj\"))
            .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"public\s+(?:sealed\s+|partial\s+)?class\s+([A-Za-z_]\w+Handler)\b")
                .Select(m => m.Groups[1].Value))
            .ToHashSet(StringComparer.Ordinal);

        var ignored = new HashSet<string>(StringComparer.Ordinal)
        {
            "BaseCommandHandler"
        };

        var missing = allHandlers.Where(x => !registered.Contains(x) && !ignored.Contains(x)).ToList();
        Assert.True(missing.Count == 0, $"Missing handler registrations: {string.Join(", ", missing)}");
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Xiuxian.sln")))
                return dir.FullName;
            dir = dir.Parent;
        }

        throw new InvalidOperationException("repo root not found.");
    }
}
