using System.Text;
using System.Text.Json;
using Xiuxian.Infrastructure.Hosting;
using Xiuxian.Infrastructure.Paths;
using Xiuxian.Tools.Doctor;
using Xunit;

namespace Xiuxian.Game.Tests.Governance;

public sealed class DoctorFailureCoverageTests
{
    [Fact]
    public async Task ValidateCommands_ShouldFail_ForMissingRegistration_Duplicate_AndConflicts()
    {
        using var fx = new DoctorFixture();
        fx.WriteCommandModule(
            """
            using Microsoft.Extensions.DependencyInjection;
            namespace Xiuxian.Game.Commands.Modules;
            public static class CommandRegistrationModules
            {
                public static void RegisterAllModules(IServiceCollection services)
                {
                    Register<FooHandler>(services);
                    Register<FooHandler>(services);
                    Register<BarHandler>(services);
                }
                private static void Register<T>(IServiceCollection services) {}
            }
            """);
        fx.WriteHandler("FooHandler", "测试", new[] { "别名" });
        fx.WriteHandler("BarHandler", "测试", new[] { "冲突别名" });
        fx.WriteHandler("BazHandler", "缺失注册", new[] { "冲突别名" });
        fx.WriteCommandsJsonCount(1);
        fx.WriteIgnoreFile("BazHandler");

        var cmd = new ValidateCommandsCommand();
        var exit = await cmd.ExecuteAsync(fx.Context, [], CancellationToken.None);
        Assert.NotEqual(0, exit);
    }

    [Fact]
    public async Task ValidateConfig_ShouldFail_ForMalformedAndInvalidRules()
    {
        using var fx = new DoctorFixture();
        fx.WriteGameJson("items.json",
            """
            {
              "schemaVersion": 1,
              "items": [
                { "id": "i1", "weight": 0, "dropChance": 120, "itemId": "i404" },
                { "id": "i1", "weight": 1 }
              ]
            }
            """);
        fx.WriteGameJson("broken.json", "{ bad json");

        var cmd = new ValidateConfigCommand();
        var exit = await cmd.ExecuteAsync(fx.Context, [], CancellationToken.None);
        Assert.NotEqual(0, exit);
    }

    [Fact]
    public async Task ValidateFiles_ShouldFail_ForBackupAndDuplicateCompileInclude()
    {
        using var fx = new DoctorFixture();
        fx.WriteSrc("A/Foo.cs", "namespace A; public class Foo {}");
        fx.WriteSrc("A/Foo.copy.cs", "namespace A; public class FooCopy {}");
        fx.WriteProject(
            """
            <Project Sdk="Microsoft.NET.Sdk">
              <ItemGroup>
                <Compile Include="A/Foo.cs" />
                <Compile Include="A/Foo.cs" />
                <Compile Include="A/Foo.copy.cs" />
              </ItemGroup>
            </Project>
            """);

        var cmd = new ValidateFilesCommand();
        var exit = await cmd.ExecuteAsync(fx.Context, [], CancellationToken.None);
        Assert.NotEqual(0, exit);
    }

    [Fact]
    public async Task StatsCheck_ShouldReturnNonZero_WhenGeneratedFilesStale()
    {
        using var fx = new DoctorFixture();
        fx.WriteCommandModule(
            """
            namespace Xiuxian.Game.Commands.Modules;
            public static class CommandRegistrationModules { }
            """);
        fx.WriteDoc("generated/project-stats.json", "{}");
        fx.WriteDoc("generated/project-stats.md", "stale");

        var cmd = new StatsCommand();
        var exit = await cmd.ExecuteAsync(fx.Context, ["--check"], CancellationToken.None);
        Assert.NotEqual(0, exit);
    }

    [Fact]
    public async Task Check_ShouldWritePassedStatus_WhenSucceeded()
    {
        using var fx = new DoctorFixture();
        fx.WriteCommandModule(
            """
            using Microsoft.Extensions.DependencyInjection;
            namespace Xiuxian.Game.Commands.Modules;
            public static class CommandRegistrationModules
            {
                public static void RegisterAllModules(IServiceCollection services)
                {
                    Register<FooHandler>(services);
                }
                private static void Register<T>(IServiceCollection services) {}
            }
            """);
        fx.WriteHandler("FooHandler", "测试", Array.Empty<string>());
        fx.WriteCommandsJsonCount(1);
        fx.WriteGameJson("items.json", """{"items":[{"id":"i1","key":"k1"}]}""");
        await new StatsCommand().ExecuteAsync(fx.Context, Array.Empty<string>(), CancellationToken.None);

        var exit = await new CheckCommand().ExecuteAsync(fx.Context, Array.Empty<string>(), CancellationToken.None);
        Assert.Equal(0, exit);
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(fx.Root, "data", "runtime", "doctor-last-run.json")));
        Assert.Equal("passed", doc.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Check_ShouldWriteFailedStatus_WhenFailed()
    {
        using var fx = new DoctorFixture();
        fx.WriteCommandModule(
            """
            using Microsoft.Extensions.DependencyInjection;
            namespace Xiuxian.Game.Commands.Modules;
            public static class CommandRegistrationModules
            {
                public static void RegisterAllModules(IServiceCollection services)
                {
                    Register<FooHandler>(services);
                }
                private static void Register<T>(IServiceCollection services) {}
            }
            """);
        fx.WriteHandler("FooHandler", "测试", Array.Empty<string>());
        fx.WriteCommandsJsonCount(0);
        fx.WriteGameJson("items.json", """{"items":[{"id":"i1","key":"k1"}]}""");
        await new StatsCommand().ExecuteAsync(fx.Context, Array.Empty<string>(), CancellationToken.None);

        var exit = await new CheckCommand().ExecuteAsync(fx.Context, Array.Empty<string>(), CancellationToken.None);
        Assert.NotEqual(0, exit);
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(fx.Root, "data", "runtime", "doctor-last-run.json")));
        Assert.Equal("failed", doc.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public void DoctorStatusReader_ShouldReturnNotRun_WhenStatusFileMissing()
    {
        var temp = Path.Combine(Path.GetTempPath(), "doctor-status-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            var paths = new DataPaths(temp);
            paths.EnsureCreated();
            var text = DoctorStatusReader.ReadSummary(paths, DateTimeOffset.UtcNow);
            Assert.Contains("尚未运行", text, StringComparison.Ordinal);
        }
        finally
        {
            try { Directory.Delete(temp, true); } catch { }
        }
    }

    private sealed class DoctorFixture : IDisposable
    {
        public DoctorFixture()
        {
            Root = Path.Combine(Path.GetTempPath(), "doctor-fixture-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);
            Directory.CreateDirectory(Path.Combine(Root, "src", "Xiuxian.Game.Commands", "Handlers"));
            Directory.CreateDirectory(Path.Combine(Root, "src", "Xiuxian.Game.Commands", "Modules"));
            Directory.CreateDirectory(Path.Combine(Root, "tests"));
            Directory.CreateDirectory(Path.Combine(Root, "docs", "generated"));
            Directory.CreateDirectory(Path.Combine(Root, "data", "assets", "game"));
            Directory.CreateDirectory(Path.Combine(Root, "tools", "Xiuxian.Tools.Doctor"));
            File.WriteAllText(Path.Combine(Root, "Xiuxian.sln"), "Microsoft Visual Studio Solution File");
            File.WriteAllText(Path.Combine(Root, "VERSION"), "9.9.9", Encoding.UTF8);
            File.WriteAllText(Path.Combine(Root, "docs", "00-文档索引.md"), "doc", Encoding.UTF8);
            File.WriteAllText(Path.Combine(Root, "docs", "GM指令总表.md"), "# GM", Encoding.UTF8);
            File.WriteAllText(Path.Combine(Root, "docs", "07-项目体检与优化方案.md"), "doc", Encoding.UTF8);
            Context = new DoctorContext(Root);
        }

        public string Root { get; }
        public DoctorContext Context { get; }

        public void WriteCommandModule(string content) => File.WriteAllText(Path.Combine(Root, "src", "Xiuxian.Game.Commands", "Modules", "CommandRegistrationModules.cs"), content, Encoding.UTF8);
        public void WriteHandler(string typeName, string commandName, IReadOnlyList<string> aliases)
        {
            var aliasBody = aliases.Count == 0 ? "Array.Empty<string>()" : $"new[] {{ {string.Join(", ", aliases.Select(x => $"\"{x}\""))} }}";
            var text =
                $$"""
                namespace Xiuxian.Game.Commands.Handlers;
                public sealed class {{typeName}}
                {
                    public string Name => "{{commandName}}";
                    public IEnumerable<string> Aliases => {{aliasBody}};
                }
                """;
            File.WriteAllText(Path.Combine(Root, "src", "Xiuxian.Game.Commands", "Handlers", $"{typeName}.cs"), text, Encoding.UTF8);
        }

        public void WriteCommandsJsonCount(int count)
        {
            var commands = Enumerable.Range(0, count).Select(i => $$"""{"name":"n{{i}}"}""");
            File.WriteAllText(Path.Combine(Root, "data", "assets", "game", "commands.json"), $$"""{"commands":[{{string.Join(",", commands)}}]}""", Encoding.UTF8);
        }

        public void WriteIgnoreFile(params string[] lines) =>
            File.WriteAllText(Path.Combine(Root, "tools", "Xiuxian.Tools.Doctor", "command-ignore.txt"), string.Join(Environment.NewLine, lines), Encoding.UTF8);
        public void WriteGameJson(string fileName, string content) => File.WriteAllText(Path.Combine(Root, "data", "assets", "game", fileName), content, Encoding.UTF8);
        public void WriteSrc(string relativePath, string content)
        {
            var full = Path.Combine(Root, "src", relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, content, Encoding.UTF8);
        }

        public void WriteProject(string content) => File.WriteAllText(Path.Combine(Root, "src", "Demo.csproj"), content, Encoding.UTF8);
        public void WriteDoc(string relativePath, string content)
        {
            var full = Path.Combine(Root, "docs", relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, content, Encoding.UTF8);
        }

        public void Dispose()
        {
            try { Directory.Delete(Root, true); } catch { }
        }
    }
}
